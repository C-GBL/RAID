using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace RAID_DM
{
    /// <summary>
    /// Reads HTTP text lines and raw body bytes from the same stream.
    /// </summary>
    internal sealed class HttpReader
    {
        private readonly Stream _stream;
        private readonly byte[] _buffer = new byte[32768];
        private int _pos;
        private int _len;

        public HttpReader(Stream stream)
        {
            _stream = stream;
        }

        public int Buffered
        {
            get { return _len - _pos; }
        }

        private async Task<bool> FillAsync()
        {
            if (_pos < _len) return true;
            _pos = 0;
            _len = 0;
            int n = await _stream.ReadAsync(_buffer, 0, _buffer.Length).ConfigureAwait(false);
            if (n <= 0) return false;
            _len = n;
            return true;
        }

        /// <summary>
        /// Reads one line without its line ending. Returns null on a clean end of stream.
        /// </summary>
        public async Task<string> ReadLineAsync()
        {
            var line = new StringBuilder();
            while (true)
            {
                if (!await FillAsync().ConfigureAwait(false))
                {
                    if (line.Length == 0) return null;
                    throw new IOException("Connection closed in the middle of a line.");
                }
                while (_pos < _len)
                {
                    char c = (char)_buffer[_pos++];
                    if (c == '\n')
                    {
                        if (line.Length > 0 && line[line.Length - 1] == '\r') line.Length--;
                        return line.ToString();
                    }
                    line.Append(c);
                    if (line.Length > 65536) throw new IOException("Header line too long.");
                }
            }
        }

        public async Task<int> ReadAsync(byte[] target, int offset, int count)
        {
            if (_pos < _len)
            {
                int n = Math.Min(count, _len - _pos);
                Buffer.BlockCopy(_buffer, _pos, target, offset, n);
                _pos += n;
                return n;
            }
            return await _stream.ReadAsync(target, offset, count).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// The start line and headers of an HTTP request or response.
    /// </summary>
    internal sealed class HttpHead
    {
        public static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

        // Request: method, target, version. Response: version, status code, reason.
        public string First = "";
        public string Second = "";
        public string Third = "";
        public readonly List<KeyValuePair<string, string>> Headers = new List<KeyValuePair<string, string>>();

        public string Method { get { return First; } }
        public string Target { get { return Second; } set { Second = value; } }

        public int Status
        {
            get
            {
                int status;
                return int.TryParse(Second, out status) ? status : 0;
            }
        }

        public bool IsHttp10
        {
            get
            {
                string version = First.StartsWith("HTTP/", StringComparison.OrdinalIgnoreCase) ? First : Third;
                return version.Equals("HTTP/1.0", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static async Task<HttpHead> ReadAsync(HttpReader reader)
        {
            string line;
            do
            {
                line = await reader.ReadLineAsync().ConfigureAwait(false);
                if (line == null) return null;
            }
            while (line.Length == 0);

            var head = new HttpHead();
            string[] parts = line.Split(new[] { ' ' }, 3);
            if (parts.Length < 2) throw new IOException("Malformed HTTP start line.");
            head.First = parts[0];
            head.Second = parts[1];
            head.Third = parts.Length > 2 ? parts[2] : "";

            while (true)
            {
                line = await reader.ReadLineAsync().ConfigureAwait(false);
                if (line == null) throw new IOException("Connection closed inside the headers.");
                if (line.Length == 0) break;
                if (head.Headers.Count > 500) throw new IOException("Too many headers.");

                int colon = line.IndexOf(':');
                if (colon <= 0) continue;
                head.Headers.Add(new KeyValuePair<string, string>(line.Substring(0, colon).Trim(), line.Substring(colon + 1).Trim()));
            }
            return head;
        }

        public string Get(string name)
        {
            foreach (var header in Headers)
            {
                if (header.Key.Equals(name, StringComparison.OrdinalIgnoreCase)) return header.Value;
            }
            return null;
        }

        public bool HasToken(string name, string token)
        {
            foreach (var header in Headers)
            {
                if (!header.Key.Equals(name, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (string part in header.Value.Split(','))
                {
                    if (part.Trim().Equals(token, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            return false;
        }

        public void Remove(string name)
        {
            Headers.RemoveAll(h => h.Key.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        public void Set(string name, string value)
        {
            Remove(name);
            Headers.Add(new KeyValuePair<string, string>(name, value));
        }

        /// <summary>
        /// Content-Length, or -1 when it is missing or unreadable.
        /// </summary>
        public long ContentLength
        {
            get
            {
                long length;
                string value = Get("Content-Length");
                return value != null && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out length) ? length : -1;
            }
        }

        public bool IsChunked
        {
            get { return HasToken("Transfer-Encoding", "chunked"); }
        }

        public bool WantsClose
        {
            get
            {
                if (HasToken("Connection", "close")) return true;
                return IsHttp10 && !HasToken("Connection", "keep-alive");
            }
        }

        public HttpHead Clone()
        {
            var copy = new HttpHead { First = First, Second = Second, Third = Third };
            copy.Headers.AddRange(Headers);
            return copy;
        }

        public byte[] ToBytes()
        {
            var text = new StringBuilder();
            text.Append(First).Append(' ').Append(Second).Append(' ').Append(Third).Append("\r\n");
            foreach (var header in Headers)
            {
                text.Append(header.Key).Append(": ").Append(header.Value).Append("\r\n");
            }
            text.Append("\r\n");
            return Latin1.GetBytes(text.ToString());
        }
    }

    /// <summary>
    /// Body forwarding helpers.
    /// </summary>
    internal static class Relay
    {
        public static async Task WriteAsync(Stream target, byte[] data)
        {
            await target.WriteAsync(data, 0, data.Length).ConfigureAwait(false);
        }

        public static Task WriteTextAsync(Stream target, string text)
        {
            return WriteAsync(target, HttpHead.Latin1.GetBytes(text));
        }

        public static async Task CopyFixedAsync(HttpReader source, Stream target, long count, byte[] buffer)
        {
            while (count > 0)
            {
                int n = await source.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, count)).ConfigureAwait(false);
                if (n <= 0) throw new IOException("Connection closed before the body was complete.");
                await target.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                count -= n;
            }
        }

        public static async Task CopyChunkedAsync(HttpReader source, Stream target, byte[] buffer)
        {
            while (true)
            {
                string sizeLine = await source.ReadLineAsync().ConfigureAwait(false);
                if (sizeLine == null) throw new IOException("Connection closed inside a chunked body.");
                await WriteTextAsync(target, sizeLine + "\r\n").ConfigureAwait(false);

                int semicolon = sizeLine.IndexOf(';');
                string hex = (semicolon >= 0 ? sizeLine.Substring(0, semicolon) : sizeLine).Trim();
                long size;
                if (!long.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out size))
                {
                    throw new IOException("Malformed chunk size.");
                }

                if (size == 0)
                {
                    // Trailers, ended by an empty line.
                    while (true)
                    {
                        string trailer = await source.ReadLineAsync().ConfigureAwait(false);
                        if (trailer == null) throw new IOException("Connection closed inside the trailers.");
                        await WriteTextAsync(target, trailer + "\r\n").ConfigureAwait(false);
                        if (trailer.Length == 0) return;
                    }
                }

                await CopyFixedAsync(source, target, size, buffer).ConfigureAwait(false);
                string end = await source.ReadLineAsync().ConfigureAwait(false);
                if (end == null) throw new IOException("Connection closed inside a chunked body.");
                await WriteTextAsync(target, "\r\n").ConfigureAwait(false);
            }
        }

        public static async Task CopyToEndAsync(HttpReader source, Stream target, byte[] buffer)
        {
            while (true)
            {
                int n = await source.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                if (n <= 0) return;
                await target.WriteAsync(buffer, 0, n).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Shuttles bytes in both directions until either side closes.
        /// </summary>
        public static async Task TunnelAsync(HttpReader a, Stream aStream, HttpReader b, Stream bStream)
        {
            Task first = PumpAsync(a, bStream);
            Task second = PumpAsync(b, aStream);
            await Task.WhenAny(first, second).ConfigureAwait(false);
            try { aStream.Dispose(); } catch (Exception) { }
            try { bStream.Dispose(); } catch (Exception) { }
            await Task.WhenAll(first, second).ConfigureAwait(false);
        }

        private static async Task PumpAsync(HttpReader source, Stream target)
        {
            byte[] buffer = new byte[65536];
            try
            {
                while (true)
                {
                    int n = await source.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false);
                    if (n <= 0) return;
                    await target.WriteAsync(buffer, 0, n).ConfigureAwait(false);
                    await target.FlushAsync().ConfigureAwait(false);
                }
            }
            catch (Exception)
            {
                // Either side going away ends the tunnel.
            }
        }
    }
}
