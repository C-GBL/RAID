using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace RAID_DM
{
    /// <summary>
    /// Points the Windows (WinINET) proxy setting of the current user at the local
    /// interceptor and puts the previous values back afterwards. The previous values
    /// are kept in a backup file so they can be restored even after a crash.
    /// </summary>
    internal static class SystemProxy
    {
        private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
        private static readonly string[] ValueNames = { "ProxyEnable", "ProxyServer", "ProxyOverride", "AutoConfigURL" };
        private static readonly object Sync = new object();

        private static string BackupFile
        {
            get { return Path.Combine(AppSettings.DataDir, "proxy-backup.txt"); }
        }

        public static void Enable(int port)
        {
            lock (Sync)
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, true))
                {
                    if (key == null) throw new InvalidOperationException("The Windows proxy settings could not be opened.");

                    if (!File.Exists(BackupFile))
                    {
                        var lines = new List<string>();
                        foreach (string name in ValueNames)
                        {
                            object value = key.GetValue(name);
                            if (value != null) lines.Add(name + "=" + Convert.ToString(value));
                        }
                        File.WriteAllLines(BackupFile, lines);
                    }

                    string overrides = Convert.ToString(key.GetValue("ProxyOverride") ?? "");
                    if (overrides.IndexOf("<local>", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        overrides = overrides.Length == 0 ? "<local>" : overrides + ";<local>";
                    }

                    string endpoint = "127.0.0.1:" + port;
                    key.SetValue("ProxyServer", "http=" + endpoint + ";https=" + endpoint, RegistryValueKind.String);
                    key.SetValue("ProxyOverride", overrides, RegistryValueKind.String);
                    key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
                    key.DeleteValue("AutoConfigURL", false);
                }
                Refresh();
            }
        }

        /// <summary>
        /// Restores the proxy settings saved by Enable. Does nothing when there is no backup.
        /// </summary>
        public static void Restore()
        {
            lock (Sync)
            {
                if (!File.Exists(BackupFile)) return;

                var saved = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string line in File.ReadAllLines(BackupFile))
                {
                    int eq = line.IndexOf('=');
                    if (eq > 0) saved[line.Substring(0, eq)] = line.Substring(eq + 1);
                }

                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, true))
                {
                    if (key != null)
                    {
                        foreach (string name in ValueNames)
                        {
                            string value;
                            if (!saved.TryGetValue(name, out value))
                            {
                                if (name == "ProxyEnable") key.SetValue(name, 0, RegistryValueKind.DWord);
                                else key.DeleteValue(name, false);
                            }
                            else if (name == "ProxyEnable")
                            {
                                int enabled;
                                int.TryParse(value, out enabled);
                                key.SetValue(name, enabled, RegistryValueKind.DWord);
                            }
                            else
                            {
                                key.SetValue(name, value, RegistryValueKind.String);
                            }
                        }
                    }
                }

                File.Delete(BackupFile);
                Refresh();
            }
        }

        private static void Refresh()
        {
            const int INTERNET_OPTION_REFRESH = 37;
            const int INTERNET_OPTION_SETTINGS_CHANGED = 39;
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_SETTINGS_CHANGED, IntPtr.Zero, 0);
            InternetSetOption(IntPtr.Zero, INTERNET_OPTION_REFRESH, IntPtr.Zero, 0);
        }

        [DllImport("wininet.dll", SetLastError = true)]
        private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
    }
}
