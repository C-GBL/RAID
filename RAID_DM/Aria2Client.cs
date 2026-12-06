using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace RAID_DM
{
    internal sealed class Aria2Status
    {
        public string Status = "";
        public long Total;
        public long Completed;
        public long Speed;
        public int Connections;
        public long PieceLength;
        public string Bitfield = "";
        public string ErrorMessage = "";

        public bool IsComplete { get { return Status == "complete"; } }
        public bool IsDead { get { return Status == "error" || Status == "removed"; } }

        /// <summary>
        /// Number of bytes that are finished without a gap from the start of the file.
        /// These are safe to hand to the waiting application.
        /// </summary>
        public long ContiguousBytes(long total)
        {
            if (IsComplete) return total;
            if (PieceLength <= 0 || Bitfield.Length == 0) return 0;

            long pieces = 0;
            foreach (char c in Bitfield)
            {
                int nibble = Convert.ToInt32(c.ToString(), 16);
                if (nibble == 0xF) { pieces += 4; continue; }
                for (int bit = 3; bit >= 0 && (nibble & (1 << bit)) != 0; bit--) pieces++;
                break;
            }
            return Math.Min(total, pieces * PieceLength);
        }
    }

    /// <summary>
    /// Runs aria2c as a hidden child process and talks to it over its local JSON-RPC
    /// interface. The RPC port only listens on the loopback adapter and is protected
    /// by a random secret created for each run.
    /// </summary>
    internal sealed class Aria2Client : IDisposable
    {
        private static readonly string[] StatusKeys =
        {
            "status", "totalLength", "completedLength", "downloadSpeed",
            "connections", "pieceLength", "bitfield", "errorMessage"
        };

        private readonly JavaScriptSerializer _json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        private HttpClient _http;
        private Process _process;
        private string _secret;
        private string _endpoint;

        public bool IsRunning
        {
            get { return _process != null && !_process.HasExited; }
        }

        public async Task StartAsync(string exePath)
        {
            int port = FindFreePort();
            _secret = CreateSecret();
            _endpoint = "http://127.0.0.1:" + port + "/jsonrpc";

            var args = new StringBuilder();
            args.Append("--no-conf=true --quiet=true --enable-rpc=true --rpc-listen-all=false");
            args.Append(" --rpc-listen-port=" + port);
            args.Append(" --rpc-secret=" + _secret);
            args.Append(" --stop-with-process=" + Process.GetCurrentProcess().Id);
            args.Append(" --disk-cache=0 --file-allocation=none --max-concurrent-downloads=64");
            args.Append(" --auto-file-renaming=false --allow-overwrite=true --remote-time=false");
            args.Append(" --follow-torrent=false --follow-metalink=false");
            args.Append(" --stream-piece-selector=inorder");
            args.Append(" --max-tries=5 --retry-wait=1 --connect-timeout=15 --timeout=30");
            args.Append(" --dir=\"" + AppSettings.CacheDir.TrimEnd('\\') + "\"");
            if (!HasIpv6Route()) args.Append(" --disable-ipv6=true");

            var info = new ProcessStartInfo(exePath, args.ToString())
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = AppSettings.CacheDir
            };
            // aria2c must reach the internet directly, never back through the interceptor.
            foreach (string name in new[] { "http_proxy", "https_proxy", "ftp_proxy", "all_proxy", "HTTP_PROXY", "HTTPS_PROXY", "FTP_PROXY", "ALL_PROXY" })
            {
                info.EnvironmentVariables.Remove(name);
            }

            _process = Process.Start(info);
            _http = new HttpClient(new HttpClientHandler { UseProxy = false, MaxConnectionsPerServer = 64 })
            {
                Timeout = TimeSpan.FromSeconds(15)
            };

            var watch = Stopwatch.StartNew();
            while (true)
            {
                if (_process.HasExited) throw new InvalidOperationException("aria2c exited immediately (exit code " + _process.ExitCode + ").");
                try
                {
                    await CallAsync("aria2.getVersion").ConfigureAwait(false);
                    return;
                }
                catch (Exception)
                {
                    if (watch.Elapsed > TimeSpan.FromSeconds(10)) throw new InvalidOperationException("aria2c did not answer on its local control port.");
                }
                await Task.Delay(100).ConfigureAwait(false);
            }
        }

        public async Task<string> AddUriAsync(string url, Dictionary<string, object> options)
        {
            object result = await CallAsync("aria2.addUri", new object[] { url }, options).ConfigureAwait(false);
            return Convert.ToString(result);
        }

        public async Task<Aria2Status> TellStatusAsync(string gid)
        {
            var map = await CallAsync("aria2.tellStatus", gid, StatusKeys).ConfigureAwait(false) as Dictionary<string, object>;
            var status = new Aria2Status();
            if (map == null) return status;
            status.Status = GetString(map, "status");
            status.Total = GetLong(map, "totalLength");
            status.Completed = GetLong(map, "completedLength");
            status.Speed = GetLong(map, "downloadSpeed");
            status.Connections = (int)GetLong(map, "connections");
            status.PieceLength = GetLong(map, "pieceLength");
            status.Bitfield = GetString(map, "bitfield");
            status.ErrorMessage = GetString(map, "errorMessage");
            return status;
        }

        /// <summary>
        /// Stops a download and forgets it. Never throws.
        /// </summary>
        public async Task RemoveAsync(string gid)
        {
            try { await CallAsync("aria2.forceRemove", gid).ConfigureAwait(false); } catch (Exception) { }
            try { await CallAsync("aria2.removeDownloadResult", gid).ConfigureAwait(false); } catch (Exception) { }
        }

        private async Task<object> CallAsync(string method, params object[] args)
        {
            var parameters = new List<object> { "token:" + _secret };
            parameters.AddRange(args);
            string body = _json.Serialize(new Dictionary<string, object>
            {
                { "jsonrpc", "2.0" },
                { "id", "raid" },
                { "method", method },
                { "params", parameters }
            });

            using (var content = new StringContent(body, Encoding.UTF8, "application/json"))
            using (HttpResponseMessage response = await _http.PostAsync(_endpoint, content).ConfigureAwait(false))
            {
                string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var reply = _json.DeserializeObject(text) as Dictionary<string, object>;
                if (reply == null) throw new IOException("aria2c sent an unreadable reply.");

                object error;
                if (reply.TryGetValue("error", out error) && error != null)
                {
                    var errorMap = error as Dictionary<string, object>;
                    throw new IOException("aria2c: " + (errorMap != null ? GetString(errorMap, "message") : "request failed"));
                }

                object result;
                reply.TryGetValue("result", out result);
                return result;
            }
        }

        private static string GetString(Dictionary<string, object> map, string key)
        {
            object value;
            return map.TryGetValue(key, out value) && value != null ? Convert.ToString(value) : "";
        }

        private static long GetLong(Dictionary<string, object> map, string key)
        {
            long value;
            return long.TryParse(GetString(map, key), out value) ? value : 0;
        }

        /// <summary>
        /// Asks Windows whether it has a route to the IPv6 internet. Connecting a UDP
        /// socket only performs the route lookup, nothing is sent. Without a route,
        /// aria2c is told to stay on IPv4, because it otherwise fails on hosts that
        /// also publish an IPv6 address.
        /// </summary>
        private static bool HasIpv6Route()
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Dgram, ProtocolType.Udp))
                {
                    socket.Connect(IPAddress.Parse("2001:4860:4860::8888"), 53);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static int FindFreePort()
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        private static string CreateSecret()
        {
            byte[] bytes = new byte[24];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(bytes);
            }
            var text = new StringBuilder();
            foreach (byte b in bytes) text.Append(b.ToString("x2"));
            return text.ToString();
        }

        public void Dispose()
        {
            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(3000);
                }
            }
            catch (Exception)
            {
            }
            if (_process != null) _process.Dispose();
            _process = null;
            if (_http != null) _http.Dispose();
            _http = null;
        }
    }
}
