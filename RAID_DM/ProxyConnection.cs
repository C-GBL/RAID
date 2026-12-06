using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Threading.Tasks;

namespace RAID_DM
{
    /// <summary>
    /// Serves one application connection. Ordinary traffic is forwarded unchanged.
    /// A large file response is fetched by aria2c over several connections instead
    /// and streamed back to the application in order, so the application simply sees
    /// its own download finishing sooner.
    /// </summary>
    internal sealed class ProxyConnection
    {
        private const int SendWindow = 8 * 1024 * 1024;

        private static readonly HashSet<string> HeadersNotForwardedToAria2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Host", "Connection", "Proxy-Connection", "Proxy-Authorization", "Keep-Alive", "TE", "Trailer",
            "Transfer-Encoding", "Upgrade", "Expect", "Content-Length", "Accept-Encoding", "User-Agent",
            "Range", "If-Range", "If-Match", "If-None-Match", "If-Modified-Since", "If-Unmodified-Since"
        };

        private readonly RaidEngine _engine;
        private readonly TcpClient _client;

        public ProxyConnection(RaidEngine engine, TcpClient client)
        {
            _engine = engine;
            _client = client;
        }

        private sealed class Upstream : IDisposable
        {
            public TcpClient Tcp;
            public Stream Stream;
            public HttpReader Reader;
            public string Host;
            public int Port;

            public void Dispose()
            {
                try { Stream.Dispose(); } catch (Exception) { }
                try { Tcp.Close(); } catch (Exception) { }
            }
        }

        public async Task RunAsync()
        {
            _client.NoDelay = true;
            NetworkStream stream = _client.GetStream();
            var reader = new HttpReader(stream);

            HttpHead head = await HttpHead.ReadAsync(reader).ConfigureAwait(false);
            if (head == null) return;

            if (head.Method.Equals("CONNECT", StringComparison.OrdinalIgnoreCase))
            {
                await HandleConnectAsync(stream, reader, head).ConfigureAwait(false);
            }
            else
            {
                await HttpLoopAsync(stream, reader, head, false, null, 0).ConfigureAwait(false);
            }
        }

        private async Task HandleConnectAsync(NetworkStream stream, HttpReader reader, HttpHead head)
        {
            string host;
            int port;
            if (!ParseAuthority(head.Target, 443, out host, out port) || IsSelf(host, port))
            {
                await Relay.WriteTextAsync(stream, "HTTP/1.1 400 Bad Request\r\nContent-Length: 0\r\nConnection: close\r\n\r\n").ConfigureAwait(false);
                return;
            }

            bool replied = false;
            bool intercept = _engine.CanIntercept(host) && reader.Buffered == 0;
            if (intercept)
            {
                await Relay.WriteTextAsync(stream, "HTTP/1.1 200 Connection Established\r\n\r\n").ConfigureAwait(false);
                replied = true;

                // Only TLS is opened up. Anything else inside the tunnel is forwarded blindly.
                byte[] peek = new byte[1];
                int n = await _client.Client.ReceiveAsync(new ArraySegment<byte>(peek), SocketFlags.Peek).ConfigureAwait(false);
                if (n <= 0) return;
                intercept = peek[0] == 0x16;
            }

            if (!intercept)
            {
                Upstream raw;
                try
                {
                    raw = await ConnectAsync(host, port, false).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    if (!replied)
                    {
                        await Relay.WriteTextAsync(stream, "HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n").ConfigureAwait(false);
                    }
                    return;
                }
                using (raw)
                {
                    if (!replied)
                    {
                        await Relay.WriteTextAsync(stream, "HTTP/1.1 200 Connection Established\r\n\r\n").ConfigureAwait(false);
                    }
                    await Relay.TunnelAsync(reader, stream, raw.Reader, raw.Stream).ConfigureAwait(false);
                }
                return;
            }

            using (var ssl = new SslStream(stream, false))
            {
                try
                {
                    await ssl.AuthenticateAsServerAsync(_engine.Ca.GetCertificate(host), false, SslProtocols.Tls12, false).ConfigureAwait(false);
                }
                catch (Exception)
                {
                    _engine.NoteHandshake(host, false);
                    return;
                }
                _engine.NoteHandshake(host, true);

                var secureReader = new HttpReader(ssl);
                HttpHead first = await HttpHead.ReadAsync(secureReader).ConfigureAwait(false);
                if (first == null) return;
                await HttpLoopAsync(ssl, secureReader, first, true, host, port).ConfigureAwait(false);
            }
        }

        private async Task HttpLoopAsync(Stream client, HttpReader clientReader, HttpHead first, bool tls, string tunnelHost, int tunnelPort)
        {
            byte[] buffer = new byte[65536];
            Upstream up = null;
            try
            {
                HttpHead req = first;
                while (true)
                {
                    if (req == null)
                    {
                        req = await HttpHead.ReadAsync(clientReader).ConfigureAwait(false);
                        if (req == null) return;
                    }

                    string host;
                    int port;
                    string url;
                    if (tls)
                    {
                        host = tunnelHost;
                        port = tunnelPort;
                        url = req.Target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                            ? req.Target
                            : "https://" + (req.Get("Host") ?? FormatAuthority(host, port, 443)) + req.Target;
                    }
                    else
                    {
                        string target = req.Target;
                        string authority = null;
                        if (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                        {
                            int slash = target.IndexOf('/', 7);
                            authority = slash < 0 ? target.Substring(7) : target.Substring(7, slash - 7);
                            req.Target = slash < 0 ? "/" : target.Substring(slash);
                            int at = authority.LastIndexOf('@');
                            if (at >= 0) authority = authority.Substring(at + 1);
                        }
                        if (authority == null || !ParseAuthority(authority, 80, out host, out port) || IsSelf(host, port))
                        {
                            await Relay.WriteTextAsync(client, "HTTP/1.1 400 Bad Request\r\nContent-Length: 0\r\nConnection: close\r\n\r\n").ConfigureAwait(false);
                            return;
                        }
                        url = target;
                    }

                    req.Remove("Proxy-Connection");
                    req.Remove("Proxy-Authorization");
                    if (req.HasToken("Expect", "100-continue"))
                    {
                        // Answer the expectation here so the body can be forwarded in one pass.
                        req.Remove("Expect");
                        await Relay.WriteTextAsync(client, "HTTP/1.1 100 Continue\r\n\r\n").ConfigureAwait(false);
                    }

                    bool requestChunked = req.IsChunked;
                    long requestLength = requestChunked ? -1 : req.ContentLength;
                    bool hasBody = requestChunked || requestLength > 0;

                    HttpHead resp = null;
                    for (int attempt = 0; resp == null; attempt++)
                    {
                        bool reused = up != null && up.Port == port && up.Host.Equals(host, StringComparison.OrdinalIgnoreCase);
                        if (!reused)
                        {
                            if (up != null) up.Dispose();
                            up = null;
                            try
                            {
                                up = await ConnectAsync(host, port, tls).ConfigureAwait(false);
                            }
                            catch (Exception)
                            {
                                await Relay.WriteTextAsync(client, "HTTP/1.1 502 Bad Gateway\r\nContent-Length: 0\r\nConnection: close\r\n\r\n").ConfigureAwait(false);
                                return;
                            }
                        }

                        try
                        {
                            await Relay.WriteAsync(up.Stream, req.ToBytes()).ConfigureAwait(false);
                            if (requestChunked) await Relay.CopyChunkedAsync(clientReader, up.Stream, buffer).ConfigureAwait(false);
                            else if (requestLength > 0) await Relay.CopyFixedAsync(clientReader, up.Stream, requestLength, buffer).ConfigureAwait(false);
                            await up.Stream.FlushAsync().ConfigureAwait(false);

                            resp = await HttpHead.ReadAsync(up.Reader).ConfigureAwait(false);
                            if (resp == null) throw new IOException("The server closed the connection.");
                        }
                        catch (Exception) when (reused && !hasBody && attempt == 0)
                        {
                            // A kept-alive server connection had gone stale. Try once on a fresh one.
                            up.Dispose();
                            up = null;
                            resp = null;
                        }
                    }

                    while (resp.Status >= 100 && resp.Status < 200 && resp.Status != 101)
                    {
                        await Relay.WriteAsync(client, resp.ToBytes()).ConfigureAwait(false);
                        resp = await HttpHead.ReadAsync(up.Reader).ConfigureAwait(false);
                        if (resp == null) return;
                    }

                    if (resp.Status == 101)
                    {
                        // Protocol switch (WebSocket and similar): from here on it is a plain tunnel.
                        await Relay.WriteAsync(client, resp.ToBytes()).ConfigureAwait(false);
                        await client.FlushAsync().ConfigureAwait(false);
                        await Relay.TunnelAsync(clientReader, client, up.Reader, up.Stream).ConfigureAwait(false);
                        return;
                    }

                    bool noBody = req.Method.Equals("HEAD", StringComparison.OrdinalIgnoreCase) || resp.Status == 204 || resp.Status == 304;
                    bool responseChunked = resp.IsChunked;
                    long responseLength = responseChunked ? -1 : resp.ContentLength;
                    bool closeAfter = req.WantsClose || resp.WantsClose || (!noBody && !responseChunked && responseLength < 0);

                    if (!noBody && ShouldAccelerate(req, resp, responseLength, host))
                    {
                        Upstream original = up;
                        bool accelerated = await AccelerateAsync(client, req, resp, url, responseLength, host, port, tls, original, buffer).ConfigureAwait(false);
                        if (accelerated)
                        {
                            up = null;
                            if (closeAfter) return;
                            req = null;
                            continue;
                        }
                    }

                    await Relay.WriteAsync(client, resp.ToBytes()).ConfigureAwait(false);
                    if (!noBody)
                    {
                        if (responseChunked) await Relay.CopyChunkedAsync(up.Reader, client, buffer).ConfigureAwait(false);
                        else if (responseLength >= 0) await Relay.CopyFixedAsync(up.Reader, client, responseLength, buffer).ConfigureAwait(false);
                        else await Relay.CopyToEndAsync(up.Reader, client, buffer).ConfigureAwait(false);
                    }
                    await client.FlushAsync().ConfigureAwait(false);

                    if (closeAfter) return;
                    req = null;
                }
            }
            finally
            {
                if (up != null) up.Dispose();
            }
        }

        /// <summary>
        /// A response is handed to aria2c when it is a complete, uncompressed file of
        /// known size that is large enough and whose server supports range requests.
        /// </summary>
        private bool ShouldAccelerate(HttpHead req, HttpHead resp, long length, string host)
        {
            AppSettings settings = _engine.Settings;
            Aria2Client aria = _engine.Aria;
            if (aria == null || !aria.IsRunning) return false;
            if (!req.Method.Equals("GET", StringComparison.OrdinalIgnoreCase)) return false;
            if (resp.Status != 200) return false;
            if (req.Get("Range") != null) return false;
            if (length < (long)settings.MinSizeMb * 1024 * 1024) return false;
            if (!resp.HasToken("Accept-Ranges", "bytes")) return false;

            string encoding = resp.Get("Content-Encoding");
            if (!string.IsNullOrEmpty(encoding) && !encoding.Equals("identity", StringComparison.OrdinalIgnoreCase)) return false;
            if (settings.IsBypassed(host)) return false;
            return true;
        }

        /// <summary>
        /// Returns false when aria2c could not take the download. In that case nothing
        /// has been sent to the application yet and the original response is still
        /// intact, so the caller forwards it the ordinary way.
        /// </summary>
        private async Task<bool> AccelerateAsync(Stream client, HttpHead req, HttpHead resp, string url, long total,
            string host, int port, bool tls, Upstream original, byte[] buffer)
        {
            Aria2Client aria = _engine.Aria;
            if (aria == null) return false;

            var job = new DownloadJob { FileName = GuessFileName(resp, url, host), Host = host, Total = total };
            string name = Guid.NewGuid().ToString("N") + ".part";
            string path = Path.Combine(AppSettings.CacheDir, name);
            string gid = null;
            bool committed = false;

            _engine.AddJob(job);
            try
            {
                int streams = Math.Max(1, Math.Min(16, _engine.Settings.Streams));
                var headers = new List<string>();
                foreach (var header in req.Headers)
                {
                    if (!HeadersNotForwardedToAria2.Contains(header.Key)) headers.Add(header.Key + ": " + header.Value);
                }
                var options = new Dictionary<string, object>
                {
                    { "out", name },
                    { "split", streams.ToString() },
                    { "max-connection-per-server", streams.ToString() },
                    { "min-split-size", "1M" },
                    { "piece-length", total >= 256L * 1024 * 1024 ? "4M" : "1M" },
                    { "header", headers }
                };
                string userAgent = req.Get("User-Agent");
                if (!string.IsNullOrEmpty(userAgent)) options["user-agent"] = userAgent;

                // Start aria2c and wait until it is really receiving the same file. The
                // original response is kept open, unread, as the safety net until then.
                bool healthy = false;
                try
                {
                    gid = await aria.AddUriAsync(url, options).ConfigureAwait(false);
                    var watch = Stopwatch.StartNew();
                    while (watch.Elapsed < TimeSpan.FromSeconds(20))
                    {
                        Aria2Status status = await aria.TellStatusAsync(gid).ConfigureAwait(false);
                        if (status.IsDead) break;
                        if (status.Total > 0 && status.Total != total) break;
                        if (status.Total == total && (status.Completed > 0 || status.IsComplete))
                        {
                            healthy = true;
                            break;
                        }
                        await Task.Delay(100).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    Log.Write("aria2c could not start " + job.FileName + ": " + ex.Message);
                }

                if (!healthy)
                {
                    Log.Write(job.FileName + " from " + host + " could not be accelerated and was passed through.");
                    _engine.RemoveJob(job);
                    return false;
                }

                committed = true;
                original.Dispose();
                job.Status = "Downloading";
                Log.Write("Accelerating " + job.FileName + " from " + host + " (" + FormatSize(total) + ", " + streams + " streams).");

                await Relay.WriteAsync(client, resp.ToBytes()).ConfigureAwait(false);

                long sent = 0;
                using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 4096, true))
                {
                    while (sent < total)
                    {
                        Aria2Status status = await aria.TellStatusAsync(gid).ConfigureAwait(false);
                        job.Speed = status.Speed;
                        job.Connections = status.Connections;

                        long available = Math.Min(status.ContiguousBytes(total), sent + SendWindow);
                        if (available > sent)
                        {
                            file.Position = sent;
                            while (sent < available)
                            {
                                int n = await file.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, available - sent)).ConfigureAwait(false);
                                if (n <= 0) break;
                                await client.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                                sent += n;
                                job.Sent = sent;
                            }
                        }
                        else if (status.IsDead)
                        {
                            // aria2c gave up part way. Finish over a single ordinary connection.
                            Log.Write("aria2c stopped on " + job.FileName + " (" + status.ErrorMessage + "). Finishing over one connection.");
                            job.Status = "Single stream";
                            job.Connections = 1;
                            await FinishDirectlyAsync(client, req, host, port, tls, sent, total, job, buffer).ConfigureAwait(false);
                            sent = total;
                        }
                        else
                        {
                            await Task.Delay(150).ConfigureAwait(false);
                        }
                    }
                }

                await client.FlushAsync().ConfigureAwait(false);
                job.Sent = total;
                job.Status = "Completed";
                Log.Write("Finished " + job.FileName + ".");
                return true;
            }
            catch (Exception) when (committed)
            {
                job.Status = _engine.IsRunning ? "Canceled" : "Stopped";
                throw;
            }
            finally
            {
                job.Speed = 0;
                job.Connections = 0;
                job.Finished = true;
                if (gid != null) await aria.RemoveAsync(gid).ConfigureAwait(false);
                TryDelete(path);
                TryDelete(path + ".aria2");
            }
        }

        private async Task FinishDirectlyAsync(Stream client, HttpHead req, string host, int port, bool tls,
            long offset, long total, DownloadJob job, byte[] buffer)
        {
            using (Upstream up = await ConnectAsync(host, port, tls).ConfigureAwait(false))
            {
                HttpHead ranged = req.Clone();
                ranged.Remove("If-Match");
                ranged.Remove("If-None-Match");
                ranged.Remove("If-Modified-Since");
                ranged.Remove("If-Unmodified-Since");
                ranged.Set("Range", "bytes=" + offset + "-");
                ranged.Set("Connection", "close");
                await Relay.WriteAsync(up.Stream, ranged.ToBytes()).ConfigureAwait(false);
                await up.Stream.FlushAsync().ConfigureAwait(false);

                HttpHead resp = await HttpHead.ReadAsync(up.Reader).ConfigureAwait(false);
                string range = resp == null ? null : resp.Get("Content-Range");
                if (resp == null || resp.Status != 206 || range == null ||
                    !range.Replace(" ", "").StartsWith("bytes" + offset + "-", StringComparison.OrdinalIgnoreCase) || resp.IsChunked)
                {
                    throw new IOException("The server would not resume the download.");
                }

                long remaining = total - offset;
                while (remaining > 0)
                {
                    int n = await up.Reader.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, remaining)).ConfigureAwait(false);
                    if (n <= 0) throw new IOException("The server closed the connection early.");
                    await client.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                    remaining -= n;
                    job.Sent = total - remaining;
                }
            }
        }

        private static async Task<Upstream> ConnectAsync(string host, int port, bool tls)
        {
            var tcp = new TcpClient(AddressFamily.InterNetworkV6);
            try
            {
                tcp.Client.DualMode = true;
                tcp.NoDelay = true;
                await tcp.ConnectAsync(host, port).ConfigureAwait(false);

                Stream stream = tcp.GetStream();
                if (tls)
                {
                    // The real server certificate is validated here with the normal Windows
                    // rules. A bad certificate fails the request instead of being hidden.
                    var ssl = new SslStream(stream, false);
                    await ssl.AuthenticateAsClientAsync(host, null, SslProtocols.Tls12 | SslProtocols.Tls11 | SslProtocols.Tls, false).ConfigureAwait(false);
                    stream = ssl;
                }
                return new Upstream { Tcp = tcp, Stream = stream, Reader = new HttpReader(stream), Host = host, Port = port };
            }
            catch (Exception)
            {
                tcp.Close();
                throw;
            }
        }

        private bool IsSelf(string host, int port)
        {
            if (port != _engine.Port) return false;
            if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) return true;
            IPAddress address;
            return IPAddress.TryParse(host, out address) && IPAddress.IsLoopback(address);
        }

        private static bool ParseAuthority(string authority, int defaultPort, out string host, out int port)
        {
            host = authority;
            port = defaultPort;
            if (string.IsNullOrEmpty(authority)) return false;

            if (authority[0] == '[')
            {
                int end = authority.IndexOf(']');
                if (end < 0) return false;
                host = authority.Substring(1, end - 1);
                string rest = authority.Substring(end + 1);
                if (rest.Length == 0) return host.Length > 0;
                return rest[0] == ':' && int.TryParse(rest.Substring(1), out port) && host.Length > 0;
            }

            int colon = authority.LastIndexOf(':');
            if (colon >= 0)
            {
                host = authority.Substring(0, colon);
                return host.Length > 0 && int.TryParse(authority.Substring(colon + 1), out port);
            }
            return true;
        }

        private static string FormatAuthority(string host, int port, int defaultPort)
        {
            string text = host.IndexOf(':') >= 0 ? "[" + host + "]" : host;
            return port == defaultPort ? text : text + ":" + port;
        }

        private static string GuessFileName(HttpHead resp, string url, string host)
        {
            try
            {
                string disposition = resp.Get("Content-Disposition");
                if (disposition != null)
                {
                    foreach (string rawPart in disposition.Split(';'))
                    {
                        string part = rawPart.Trim();
                        if (part.StartsWith("filename*=", StringComparison.OrdinalIgnoreCase))
                        {
                            string value = part.Substring(10);
                            int quote = value.LastIndexOf('\'');
                            if (quote >= 0) value = value.Substring(quote + 1);
                            value = Uri.UnescapeDataString(value.Trim('"'));
                            if (value.Length > 0) return value;
                        }
                    }
                    foreach (string rawPart in disposition.Split(';'))
                    {
                        string part = rawPart.Trim();
                        if (part.StartsWith("filename=", StringComparison.OrdinalIgnoreCase))
                        {
                            string value = part.Substring(9).Trim().Trim('"');
                            if (value.Length > 0) return value;
                        }
                    }
                }

                string path = url;
                int query = path.IndexOfAny(new[] { '?', '#' });
                if (query >= 0) path = path.Substring(0, query);
                string last = Uri.UnescapeDataString(path.Substring(path.LastIndexOf('/') + 1));
                if (last.Length > 0 && !last.Equals(host, StringComparison.OrdinalIgnoreCase)) return last;
            }
            catch (Exception)
            {
            }
            return host;
        }

        public static string FormatSize(long bytes)
        {
            if (bytes >= 1024L * 1024 * 1024) return (bytes / (1024.0 * 1024 * 1024)).ToString("0.00") + " GB";
            if (bytes >= 1024 * 1024) return (bytes / (1024.0 * 1024)).ToString("0.0") + " MB";
            if (bytes >= 1024) return (bytes / 1024.0).ToString("0") + " KB";
            return bytes + " B";
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception)
            {
            }
        }
    }
}
