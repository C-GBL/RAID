using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace RAID_DM
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            bool createdNew;
            using (var mutex = new Mutex(true, "RAID_DM_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("RAID is already running. Look for its icon in the notification area.", "RAID",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                // If a previous run ended without cleaning up, put the Windows proxy
                // settings back before doing anything else.
                RestoreProxyQuietly();

                // Whatever happens, never leave Windows pointing at a proxy that is gone.
                AppDomain.CurrentDomain.UnhandledException += (s, e) => RestoreProxyQuietly();
                AppDomain.CurrentDomain.ProcessExit += (s, e) => RestoreProxyQuietly();

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm(args.Contains("--minimized", StringComparer.OrdinalIgnoreCase)));
            }
        }

        private static void RestoreProxyQuietly()
        {
            try
            {
                SystemProxy.Restore();
            }
            catch (Exception)
            {
            }
        }
    }
}
