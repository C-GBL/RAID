using System;
using System.IO;
using System.Xml.Serialization;

namespace RAID_DM
{
    /// <summary>
    /// User settings, stored as XML under %APPDATA%\RAID.
    /// </summary>
    public class AppSettings
    {
        public int Streams = 8;
        public int MinSizeMb = 5;
        public int ProxyPort = 8877;
        public bool InterceptHttps = false;
        public bool StartWithWindows = false;
        public bool AutoStart = false;
        public string Aria2Path = "";
        public string BypassHosts = "";

        public static string DataDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "RAID");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static string CacheDir
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RAID", "cache");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        private static string FilePath
        {
            get { return Path.Combine(DataDir, "settings.xml"); }
        }

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    var serializer = new XmlSerializer(typeof(AppSettings));
                    using (var stream = File.OpenRead(FilePath))
                    {
                        var loaded = (AppSettings)serializer.Deserialize(stream);
                        loaded.Normalize();
                        return loaded;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write("Could not read settings, using defaults: " + ex.Message);
            }
            return new AppSettings();
        }

        public void Save()
        {
            Normalize();
            var serializer = new XmlSerializer(typeof(AppSettings));
            using (var stream = File.Create(FilePath))
            {
                serializer.Serialize(stream, this);
            }
        }

        private void Normalize()
        {
            Streams = Math.Max(1, Math.Min(16, Streams));
            MinSizeMb = Math.Max(1, Math.Min(100000, MinSizeMb));
            if (ProxyPort < 1024 || ProxyPort > 65535) ProxyPort = 8877;
            if (Aria2Path == null) Aria2Path = "";
            if (BypassHosts == null) BypassHosts = "";
        }

        /// <summary>
        /// True when the host matches an entry in the bypass list. An entry matches
        /// the host itself and any subdomain of it.
        /// </summary>
        public bool IsBypassed(string host)
        {
            string list = BypassHosts;
            if (string.IsNullOrWhiteSpace(list)) return false;
            foreach (string raw in list.Split(new[] { '\r', '\n', ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string entry = raw.Trim().TrimStart('*').TrimStart('.');
                if (entry.Length == 0) continue;
                if (host.Equals(entry, StringComparison.OrdinalIgnoreCase)) return true;
                if (host.EndsWith("." + entry, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>
        /// Finds aria2c.exe: the configured path, then next to the application, then PATH.
        /// Returns null when it cannot be found.
        /// </summary>
        public string ResolveAria2Path()
        {
            if (!string.IsNullOrWhiteSpace(Aria2Path) && File.Exists(Aria2Path)) return Aria2Path;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            foreach (string candidate in new[] { Path.Combine(baseDir, "aria2c.exe"), Path.Combine(baseDir, "tools", "aria2c.exe") })
            {
                if (File.Exists(candidate)) return candidate;
            }

            string pathVar = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string dir in pathVar.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                try
                {
                    string candidate = Path.Combine(dir.Trim(), "aria2c.exe");
                    if (File.Exists(candidate)) return candidate;
                }
                catch (ArgumentException)
                {
                }
            }
            return null;
        }
    }

    /// <summary>
    /// Minimal log fan-out. The main window subscribes and shows the lines.
    /// </summary>
    internal static class Log
    {
        public static event Action<string> Line;

        public static void Write(string message)
        {
            var handler = Line;
            if (handler != null)
            {
                handler(DateTime.Now.ToString("HH:mm:ss") + "  " + message);
            }
        }
    }
}
