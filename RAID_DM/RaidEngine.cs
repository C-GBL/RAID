using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace RAID_DM
{
    /// <summary>
    /// One accelerated download, as shown in the list.
    /// </summary>
    internal sealed class DownloadJob
    {
        private static int _nextId;

        public readonly int Id = Interlocked.Increment(ref _nextId);
        public string FileName = "";
        public string Host = "";
        public long Total;
        public long Sent;
        public long Speed;
        public int Connections;
        public string Status = "Starting";
        public bool Finished;
    }

    /// <summary>
    /// Owns the moving parts: the aria2c child process, the local certificate
    /// authority, the listening socket and the Windows proxy switch.
    /// </summary>
    internal sealed class RaidEngine
    {
        private const int HandshakeFailureLimit = 3;

        private readonly ConcurrentDictionary<TcpClient, byte> _clients = new ConcurrentDictionary<TcpClient, byte>();
        private readonly ConcurrentDictionary<string, int> _handshakeFailures = new ConcurrentDictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, byte> _handshakeSuccesses = new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        private readonly List<DownloadJob> _jobs = new List<DownloadJob>();
        private TcpListener _listener;

        public RaidEngine(AppSettings settings)
        {
            Settings = settings;
        }

        public AppSettings Settings { get; set; }
        public Aria2Client Aria { get; private set; }
        public CertificateAuthority Ca { get; private set; }
        public bool IsRunning { get; private set; }
        public int Port { get; private set; }

        public bool HttpsActive
        {
            get { return Ca != null; }
        }

        /// <summary>
        /// Starts aria2c and the interceptor. With setSystemProxy the Windows proxy
        /// setting is pointed at the interceptor so applications start using it.
        /// </summary>
        public async Task StartAsync(bool setSystemProxy, bool requireTrustedCertificate)
        {
            if (IsRunning) return;

            string aria2Path = Settings.ResolveAria2Path();
            if (aria2Path == null)
            {
                throw new FileNotFoundException("aria2c.exe was not found. Set its location on the Settings tab.");
            }

            CleanCache();
            try
            {
                Aria = new Aria2Client();
                await Aria.StartAsync(aria2Path).ConfigureAwait(false);

                if (Settings.InterceptHttps)
                {
                    Ca = CertificateAuthority.Load(requireTrustedCertificate);
                    if (Ca == null) Log.Write("The RAID certificate is not installed, so HTTPS downloads are passed through untouched.");
                }

                Port = Settings.ProxyPort;
                _listener = new TcpListener(IPAddress.Loopback, Port);
                try
                {
                    _listener.Start(512);
                }
                catch (SocketException)
                {
                    throw new InvalidOperationException("Port " + Port + " is already in use. Choose another port on the Settings tab.");
                }

                IsRunning = true;
                var acceptLoop = AcceptLoopAsync(_listener);

                if (setSystemProxy) SystemProxy.Enable(Port);
                Log.Write("Interception started on 127.0.0.1:" + Port + (HttpsActive ? " with HTTPS acceleration." : "."));
            }
            catch (Exception)
            {
                Stop();
                throw;
            }
        }

        public void Stop()
        {
            bool wasRunning = IsRunning;
            IsRunning = false;

            try { SystemProxy.Restore(); }
            catch (Exception ex) { Log.Write("Could not restore the Windows proxy settings: " + ex.Message); }

            if (_listener != null)
            {
                try { _listener.Stop(); } catch (Exception) { }
                _listener = null;
            }
            foreach (TcpClient client in _clients.Keys)
            {
                try { client.Close(); } catch (Exception) { }
            }
            _clients.Clear();

            if (Aria != null)
            {
                Aria.Dispose();
                Aria = null;
            }
            if (Ca != null)
            {
                Ca.Dispose();
                Ca = null;
            }
            _handshakeFailures.Clear();
            _handshakeSuccesses.Clear();
            CleanCache();

            if (wasRunning) Log.Write("Interception stopped.");
        }

        private async Task AcceptLoopAsync(TcpListener listener)
        {
            while (true)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                }
                catch (Exception)
                {
                    return;
                }

                _clients[client] = 0;
                var ignored = Task.Run(async () =>
                {
                    try
                    {
                        await new ProxyConnection(this, client).RunAsync().ConfigureAwait(false);
                    }
                    catch (Exception)
                    {
                    }
                    finally
                    {
                        byte removed;
                        _clients.TryRemove(client, out removed);
                        try { client.Close(); } catch (Exception) { }
                    }
                });
            }
        }

        /// <summary>
        /// True when HTTPS traffic to the host should be opened up to look for downloads.
        /// </summary>
        public bool CanIntercept(string host)
        {
            if (Ca == null) return false;
            if (Settings.IsBypassed(host)) return false;
            int failures;
            if (_handshakeFailures.TryGetValue(host, out failures) && failures >= HandshakeFailureLimit) return false;
            return true;
        }

        public void NoteHandshake(string host, bool success)
        {
            if (success)
            {
                _handshakeSuccesses[host] = 0;
                return;
            }
            if (_handshakeSuccesses.ContainsKey(host)) return;

            // An application that keeps refusing the RAID certificate (certificate
            // pinning, or its own trust store) is left alone for the rest of the session.
            int failures = _handshakeFailures.AddOrUpdate(host, 1, (h, count) => count + 1);
            if (failures == HandshakeFailureLimit)
            {
                Log.Write(host + " does not accept the RAID certificate. It is passed through untouched from now on.");
            }
        }

        public void AddJob(DownloadJob job)
        {
            lock (_jobs)
            {
                _jobs.Add(job);
                // Keep the list from growing without bound.
                for (int i = 0; _jobs.Count > 200 && i < _jobs.Count; )
                {
                    if (_jobs[i].Finished) _jobs.RemoveAt(i);
                    else i++;
                }
            }
        }

        public void RemoveJob(DownloadJob job)
        {
            lock (_jobs)
            {
                _jobs.Remove(job);
            }
        }

        public void ClearFinishedJobs()
        {
            lock (_jobs)
            {
                _jobs.RemoveAll(j => j.Finished);
            }
        }

        public List<DownloadJob> SnapshotJobs()
        {
            lock (_jobs)
            {
                return new List<DownloadJob>(_jobs);
            }
        }

        private static void CleanCache()
        {
            try
            {
                foreach (string file in Directory.GetFiles(AppSettings.CacheDir))
                {
                    try { File.Delete(file); } catch (Exception) { }
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
