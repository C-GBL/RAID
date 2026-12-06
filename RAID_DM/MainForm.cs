using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RAID_DM
{
    public partial class MainForm : Form
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private readonly bool _startMinimized;
        private readonly AppSettings _settings;
        private readonly RaidEngine _engine;
        private readonly Dictionary<int, ListViewItem> _rows = new Dictionary<int, ListViewItem>();
        private readonly List<string> _pendingLog = new List<string>();
        private bool _busy;

        public MainForm() : this(false)
        {
        }

        public MainForm(bool startMinimized)
        {
            InitializeComponent();

            _startMinimized = startMinimized;
            Icon = CreateIcon();
            notifyIcon.Icon = Icon;

            // Stops the list from flickering while it refreshes.
            typeof(Control).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(lvDownloads, true, null);

            Log.Line += OnLogLine;
            _settings = AppSettings.Load();
            _engine = new RaidEngine(_settings);

            ShowSettings();
            UpdateCertificateState();
            UpdateStatus();
        }

        private async void MainForm_Load(object sender, EventArgs e)
        {
            lock (_pendingLog)
            {
                foreach (string line in _pendingLog) AppendLog(line);
                _pendingLog.Clear();
            }

            if (_startMinimized)
            {
                WindowState = FormWindowState.Minimized;
                BeginInvoke(new Action(Hide));
            }
            if (_settings.AutoStart)
            {
                await ToggleAsync(_startMinimized);
            }
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            // Minimizing sends the window to the notification area.
            if (WindowState == FormWindowState.Minimized) Hide();
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            uiTimer.Stop();
            Log.Line -= OnLogLine;
            _engine.Stop();
            notifyIcon.Visible = false;
        }

        private async void btnToggle_Click(object sender, EventArgs e)
        {
            await ToggleAsync(false);
        }

        private async void menuToggle_Click(object sender, EventArgs e)
        {
            await ToggleAsync(false);
        }

        private void menuOpen_Click(object sender, EventArgs e)
        {
            RestoreWindow();
        }

        private void notifyIcon_DoubleClick(object sender, EventArgs e)
        {
            RestoreWindow();
        }

        private void menuExit_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void btnClearFinished_Click(object sender, EventArgs e)
        {
            _engine.ClearFinishedJobs();
            RefreshDownloads();
        }

        private void btnBrowse_Click(object sender, EventArgs e)
        {
            if (openFileDialog.ShowDialog(this) == DialogResult.OK)
            {
                txtAria2Path.Text = openFileDialog.FileName;
            }
        }

        private void btnCertificate_Click(object sender, EventArgs e)
        {
            if (CertificateAuthority.IsInstalled())
            {
                DialogResult answer = MessageBox.Show(this,
                    "Remove the RAID certificate? HTTPS downloads will no longer be accelerated.",
                    "RAID", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (answer != DialogResult.Yes) return;

                bool restart = _engine.IsRunning && _engine.HttpsActive;
                if (restart) _engine.Stop();
                try
                {
                    CertificateAuthority.Uninstall();
                    Log.Write("The RAID certificate was removed.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, "The certificate could not be removed. " + ex.Message, "RAID",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                if (!CertificateAuthority.IsInstalled())
                {
                    chkHttps.Checked = false;
                    _settings.InterceptHttps = false;
                    TrySaveSettings();
                }
                UpdateCertificateState();
                UpdateStatus();
                if (restart)
                {
                    var ignored = ToggleAsync(false);
                }
            }
            else
            {
                InstallCertificate();
                UpdateCertificateState();
            }
        }

        private async void btnApply_Click(object sender, EventArgs e)
        {
            if (_busy) return;

            bool wantHttps = chkHttps.Checked;
            if (wantHttps && !CertificateAuthority.IsInstalled() && !InstallCertificate())
            {
                wantHttps = false;
                chkHttps.Checked = false;
            }
            UpdateCertificateState();

            int port = (int)numPort.Value;
            string aria2Path = txtAria2Path.Text.Trim();
            bool restart = _engine.IsRunning &&
                (port != _settings.ProxyPort || wantHttps != _settings.InterceptHttps || aria2Path != _settings.Aria2Path);

            _settings.Streams = (int)numStreams.Value;
            _settings.MinSizeMb = (int)numMinSize.Value;
            _settings.ProxyPort = port;
            _settings.Aria2Path = aria2Path;
            _settings.InterceptHttps = wantHttps;
            _settings.StartWithWindows = chkStartWithWindows.Checked;
            _settings.AutoStart = chkAutoStart.Checked;
            _settings.BypassHosts = txtBypass.Text;
            TrySaveSettings();
            ApplyStartWithWindows();

            if (restart)
            {
                await ToggleAsync(false);
                await ToggleAsync(false);
            }
            UpdateStatus();
            Log.Write("Settings applied.");
        }

        private void uiTimer_Tick(object sender, EventArgs e)
        {
            RefreshDownloads();
        }

        /// <summary>
        /// Starts interception when it is off and stops it when it is on.
        /// </summary>
        private async Task ToggleAsync(bool quiet)
        {
            if (_busy) return;
            _busy = true;
            btnToggle.Enabled = false;
            menuToggle.Enabled = false;
            try
            {
                if (_engine.IsRunning) await Task.Run(() => _engine.Stop());
                else await _engine.StartAsync(true, true);
            }
            catch (Exception ex)
            {
                Log.Write("Could not start: " + ex.Message);
                if (!quiet)
                {
                    MessageBox.Show(this, ex.Message, "RAID", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                _busy = false;
                if (!IsDisposed)
                {
                    btnToggle.Enabled = true;
                    menuToggle.Enabled = true;
                    UpdateStatus();
                }
            }
        }

        private bool InstallCertificate()
        {
            DialogResult answer = MessageBox.Show(this,
                "To speed up HTTPS downloads, RAID has to read HTTPS traffic on this computer. " +
                "It does this with a certificate that is created on this machine and trusted only for your Windows account. " +
                "The private key never leaves this computer, and you can remove the certificate here at any time.\r\n\r\n" +
                "Windows will ask you to confirm. Continue?",
                "RAID", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (answer != DialogResult.Yes) return false;

            bool installed = false;
            try
            {
                installed = CertificateAuthority.Install();
            }
            catch (Exception ex)
            {
                Log.Write("Certificate installation failed: " + ex.Message);
            }

            if (installed) Log.Write("The RAID certificate was installed for this Windows account.");
            else MessageBox.Show(this, "The certificate was not installed.", "RAID", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return installed;
        }

        private void ShowSettings()
        {
            numStreams.Value = Clamp(_settings.Streams, numStreams);
            numMinSize.Value = Clamp(_settings.MinSizeMb, numMinSize);
            numPort.Value = Clamp(_settings.ProxyPort, numPort);
            txtAria2Path.Text = _settings.Aria2Path;
            chkHttps.Checked = _settings.InterceptHttps;
            chkStartWithWindows.Checked = _settings.StartWithWindows;
            chkAutoStart.Checked = _settings.AutoStart;
            txtBypass.Text = _settings.BypassHosts;
        }

        private static decimal Clamp(int value, NumericUpDown control)
        {
            return Math.Max(control.Minimum, Math.Min(control.Maximum, value));
        }

        private void TrySaveSettings()
        {
            try
            {
                _settings.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "The settings could not be saved. " + ex.Message, "RAID",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ApplyStartWithWindows()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (_settings.StartWithWindows) key.SetValue("RAID", "\"" + Application.ExecutablePath + "\" --minimized");
                    else key.DeleteValue("RAID", false);
                }
            }
            catch (Exception ex)
            {
                Log.Write("Could not change the Windows startup entry: " + ex.Message);
            }
        }

        private void UpdateCertificateState()
        {
            bool installed = CertificateAuthority.IsInstalled();
            btnCertificate.Text = installed ? "Remove certificate" : "Install certificate";
            lblCertificate.Text = installed ? "Certificate installed" : "Certificate not installed";
        }

        private void UpdateStatus()
        {
            bool running = _engine.IsRunning;
            lblStatus.Text = running ? "Interception is on" : "Interception is off";
            lblDetail.Text = running
                ? "Listening on 127.0.0.1:" + _engine.Port + ". Up to " + _settings.Streams + " streams per download. HTTPS acceleration is " + (_engine.HttpsActive ? "on." : "off.")
                : "Downloads are not being redirected.";
            btnToggle.Text = running ? "Stop" : "Start";
            menuToggle.Text = running ? "Stop interception" : "Start interception";
            notifyIcon.Text = running ? "RAID is on" : "RAID is off";
        }

        private void RefreshDownloads()
        {
            List<DownloadJob> jobs = _engine.SnapshotJobs();
            var alive = new HashSet<int>();
            int active = 0;
            long speed = 0;

            lvDownloads.BeginUpdate();
            try
            {
                foreach (DownloadJob job in jobs)
                {
                    alive.Add(job.Id);
                    if (!job.Finished)
                    {
                        active++;
                        speed += job.Speed;
                    }

                    ListViewItem row;
                    if (!_rows.TryGetValue(job.Id, out row))
                    {
                        row = new ListViewItem(new[] { "", "", "", "", "", "", "" });
                        _rows[job.Id] = row;
                        lvDownloads.Items.Add(row);
                    }

                    SetCell(row, 0, job.FileName);
                    SetCell(row, 1, job.Host);
                    SetCell(row, 2, ProxyConnection.FormatSize(job.Total));
                    SetCell(row, 3, job.Total > 0 ? (job.Sent * 100 / job.Total) + "%" : "");
                    SetCell(row, 4, job.Finished ? "" : ProxyConnection.FormatSize(job.Speed) + "/s");
                    SetCell(row, 5, job.Connections > 0 ? job.Connections.ToString() : "");
                    SetCell(row, 6, job.Status);
                }

                var gone = new List<int>();
                foreach (int id in _rows.Keys)
                {
                    if (!alive.Contains(id)) gone.Add(id);
                }
                foreach (int id in gone)
                {
                    lvDownloads.Items.Remove(_rows[id]);
                    _rows.Remove(id);
                }
            }
            finally
            {
                lvDownloads.EndUpdate();
            }

            lblTotals.Text = active == 0
                ? "No active downloads"
                : active + (active == 1 ? " active download, " : " active downloads, ") + ProxyConnection.FormatSize(speed) + "/s";
        }

        private static void SetCell(ListViewItem row, int index, string text)
        {
            if (row.SubItems[index].Text != text) row.SubItems[index].Text = text;
        }

        private void RestoreWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        private void OnLogLine(string line)
        {
            if (IsDisposed) return;
            if (!IsHandleCreated)
            {
                lock (_pendingLog) _pendingLog.Add(line);
                return;
            }
            try
            {
                BeginInvoke(new Action<string>(AppendLog), line);
            }
            catch (InvalidOperationException)
            {
                // The window closed while a background task was logging.
            }
        }

        private void AppendLog(string line)
        {
            if (txtLog.TextLength > 200000) txtLog.Clear();
            txtLog.AppendText(line + Environment.NewLine);
        }

        private static Icon CreateIcon()
        {
            using (var bitmap = new Bitmap(32, 32))
            {
                using (Graphics g = Graphics.FromImage(bitmap))
                using (var background = new SolidBrush(Color.FromArgb(0, 120, 215)))
                using (var font = new Font("Segoe UI", 17F, FontStyle.Bold, GraphicsUnit.Pixel))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                    g.Clear(Color.Transparent);
                    g.FillEllipse(background, 1, 1, 30, 30);
                    g.DrawString("R", font, Brushes.White, new RectangleF(0, 0, 32, 33), format);
                }
                return Icon.FromHandle(bitmap.GetHicon());
            }
        }
    }
}
