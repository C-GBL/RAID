namespace RAID_DM
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.panelTop = new System.Windows.Forms.Panel();
            this.btnToggle = new System.Windows.Forms.Button();
            this.lblDetail = new System.Windows.Forms.Label();
            this.lblStatus = new System.Windows.Forms.Label();
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabDownloads = new System.Windows.Forms.TabPage();
            this.lvDownloads = new System.Windows.Forms.ListView();
            this.colFile = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colSource = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colSize = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colProgress = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colSpeed = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colStreams = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.colStatus = ((System.Windows.Forms.ColumnHeader)(new System.Windows.Forms.ColumnHeader()));
            this.panelDownloadsBottom = new System.Windows.Forms.Panel();
            this.btnClearFinished = new System.Windows.Forms.Button();
            this.tabSettings = new System.Windows.Forms.TabPage();
            this.btnApply = new System.Windows.Forms.Button();
            this.txtBypass = new System.Windows.Forms.TextBox();
            this.lblBypass = new System.Windows.Forms.Label();
            this.chkAutoStart = new System.Windows.Forms.CheckBox();
            this.chkStartWithWindows = new System.Windows.Forms.CheckBox();
            this.lblCertificate = new System.Windows.Forms.Label();
            this.btnCertificate = new System.Windows.Forms.Button();
            this.chkHttps = new System.Windows.Forms.CheckBox();
            this.btnBrowse = new System.Windows.Forms.Button();
            this.txtAria2Path = new System.Windows.Forms.TextBox();
            this.lblAria2Path = new System.Windows.Forms.Label();
            this.numPort = new System.Windows.Forms.NumericUpDown();
            this.lblPort = new System.Windows.Forms.Label();
            this.numMinSize = new System.Windows.Forms.NumericUpDown();
            this.lblMinSize = new System.Windows.Forms.Label();
            this.numStreams = new System.Windows.Forms.NumericUpDown();
            this.lblStreams = new System.Windows.Forms.Label();
            this.tabLog = new System.Windows.Forms.TabPage();
            this.txtLog = new System.Windows.Forms.TextBox();
            this.statusStrip = new System.Windows.Forms.StatusStrip();
            this.lblTotals = new System.Windows.Forms.ToolStripStatusLabel();
            this.notifyIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.trayMenu = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.menuOpen = new System.Windows.Forms.ToolStripMenuItem();
            this.menuToggle = new System.Windows.Forms.ToolStripMenuItem();
            this.menuSeparator = new System.Windows.Forms.ToolStripSeparator();
            this.menuExit = new System.Windows.Forms.ToolStripMenuItem();
            this.uiTimer = new System.Windows.Forms.Timer(this.components);
            this.openFileDialog = new System.Windows.Forms.OpenFileDialog();
            this.panelTop.SuspendLayout();
            this.tabControl.SuspendLayout();
            this.tabDownloads.SuspendLayout();
            this.panelDownloadsBottom.SuspendLayout();
            this.tabSettings.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPort)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMinSize)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.numStreams)).BeginInit();
            this.tabLog.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.trayMenu.SuspendLayout();
            this.SuspendLayout();
            //
            // panelTop
            //
            this.panelTop.BackColor = System.Drawing.SystemColors.Window;
            this.panelTop.Controls.Add(this.btnToggle);
            this.panelTop.Controls.Add(this.lblDetail);
            this.panelTop.Controls.Add(this.lblStatus);
            this.panelTop.Dock = System.Windows.Forms.DockStyle.Top;
            this.panelTop.Location = new System.Drawing.Point(0, 0);
            this.panelTop.Name = "panelTop";
            this.panelTop.Size = new System.Drawing.Size(784, 72);
            this.panelTop.TabIndex = 0;
            //
            // btnToggle
            //
            this.btnToggle.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnToggle.Location = new System.Drawing.Point(648, 19);
            this.btnToggle.Name = "btnToggle";
            this.btnToggle.Size = new System.Drawing.Size(120, 34);
            this.btnToggle.TabIndex = 0;
            this.btnToggle.Text = "Start";
            this.btnToggle.UseVisualStyleBackColor = true;
            this.btnToggle.Click += new System.EventHandler(this.btnToggle_Click);
            //
            // lblDetail
            //
            this.lblDetail.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lblDetail.AutoEllipsis = true;
            this.lblDetail.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblDetail.Location = new System.Drawing.Point(17, 42);
            this.lblDetail.Name = "lblDetail";
            this.lblDetail.Size = new System.Drawing.Size(615, 18);
            this.lblDetail.TabIndex = 2;
            this.lblDetail.Text = "Downloads are not being redirected.";
            //
            // lblStatus
            //
            this.lblStatus.AutoSize = true;
            this.lblStatus.Font = new System.Drawing.Font("Segoe UI Semibold", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblStatus.Location = new System.Drawing.Point(15, 14);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new System.Drawing.Size(153, 21);
            this.lblStatus.TabIndex = 1;
            this.lblStatus.Text = "Interception is off";
            //
            // tabControl
            //
            this.tabControl.Controls.Add(this.tabDownloads);
            this.tabControl.Controls.Add(this.tabSettings);
            this.tabControl.Controls.Add(this.tabLog);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Location = new System.Drawing.Point(0, 72);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(784, 467);
            this.tabControl.TabIndex = 1;
            //
            // tabDownloads
            //
            this.tabDownloads.Controls.Add(this.lvDownloads);
            this.tabDownloads.Controls.Add(this.panelDownloadsBottom);
            this.tabDownloads.Location = new System.Drawing.Point(4, 24);
            this.tabDownloads.Name = "tabDownloads";
            this.tabDownloads.Padding = new System.Windows.Forms.Padding(3);
            this.tabDownloads.Size = new System.Drawing.Size(776, 439);
            this.tabDownloads.TabIndex = 0;
            this.tabDownloads.Text = "Downloads";
            this.tabDownloads.UseVisualStyleBackColor = true;
            //
            // lvDownloads
            //
            this.lvDownloads.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.lvDownloads.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colFile,
            this.colSource,
            this.colSize,
            this.colProgress,
            this.colSpeed,
            this.colStreams,
            this.colStatus});
            this.lvDownloads.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lvDownloads.FullRowSelect = true;
            this.lvDownloads.HideSelection = false;
            this.lvDownloads.Location = new System.Drawing.Point(3, 3);
            this.lvDownloads.Name = "lvDownloads";
            this.lvDownloads.Size = new System.Drawing.Size(770, 389);
            this.lvDownloads.TabIndex = 0;
            this.lvDownloads.UseCompatibleStateImageBehavior = false;
            this.lvDownloads.View = System.Windows.Forms.View.Details;
            //
            // colFile
            //
            this.colFile.Text = "File";
            this.colFile.Width = 240;
            //
            // colSource
            //
            this.colSource.Text = "Source";
            this.colSource.Width = 150;
            //
            // colSize
            //
            this.colSize.Text = "Size";
            this.colSize.Width = 80;
            //
            // colProgress
            //
            this.colProgress.Text = "Progress";
            this.colProgress.Width = 70;
            //
            // colSpeed
            //
            this.colSpeed.Text = "Speed";
            this.colSpeed.Width = 85;
            //
            // colStreams
            //
            this.colStreams.Text = "Streams";
            //
            // colStatus
            //
            this.colStatus.Text = "Status";
            this.colStatus.Width = 85;
            //
            // panelDownloadsBottom
            //
            this.panelDownloadsBottom.Controls.Add(this.btnClearFinished);
            this.panelDownloadsBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.panelDownloadsBottom.Location = new System.Drawing.Point(3, 392);
            this.panelDownloadsBottom.Name = "panelDownloadsBottom";
            this.panelDownloadsBottom.Size = new System.Drawing.Size(770, 44);
            this.panelDownloadsBottom.TabIndex = 1;
            //
            // btnClearFinished
            //
            this.btnClearFinished.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnClearFinished.Location = new System.Drawing.Point(642, 9);
            this.btnClearFinished.Name = "btnClearFinished";
            this.btnClearFinished.Size = new System.Drawing.Size(120, 27);
            this.btnClearFinished.TabIndex = 0;
            this.btnClearFinished.Text = "Clear finished";
            this.btnClearFinished.UseVisualStyleBackColor = true;
            this.btnClearFinished.Click += new System.EventHandler(this.btnClearFinished_Click);
            //
            // tabSettings
            //
            this.tabSettings.Controls.Add(this.btnApply);
            this.tabSettings.Controls.Add(this.txtBypass);
            this.tabSettings.Controls.Add(this.lblBypass);
            this.tabSettings.Controls.Add(this.chkAutoStart);
            this.tabSettings.Controls.Add(this.chkStartWithWindows);
            this.tabSettings.Controls.Add(this.lblCertificate);
            this.tabSettings.Controls.Add(this.btnCertificate);
            this.tabSettings.Controls.Add(this.chkHttps);
            this.tabSettings.Controls.Add(this.btnBrowse);
            this.tabSettings.Controls.Add(this.txtAria2Path);
            this.tabSettings.Controls.Add(this.lblAria2Path);
            this.tabSettings.Controls.Add(this.numPort);
            this.tabSettings.Controls.Add(this.lblPort);
            this.tabSettings.Controls.Add(this.numMinSize);
            this.tabSettings.Controls.Add(this.lblMinSize);
            this.tabSettings.Controls.Add(this.numStreams);
            this.tabSettings.Controls.Add(this.lblStreams);
            this.tabSettings.Location = new System.Drawing.Point(4, 24);
            this.tabSettings.Name = "tabSettings";
            this.tabSettings.Padding = new System.Windows.Forms.Padding(3);
            this.tabSettings.Size = new System.Drawing.Size(776, 439);
            this.tabSettings.TabIndex = 1;
            this.tabSettings.Text = "Settings";
            this.tabSettings.UseVisualStyleBackColor = true;
            //
            // btnApply
            //
            this.btnApply.Location = new System.Drawing.Point(260, 386);
            this.btnApply.Name = "btnApply";
            this.btnApply.Size = new System.Drawing.Size(120, 30);
            this.btnApply.TabIndex = 16;
            this.btnApply.Text = "Apply";
            this.btnApply.UseVisualStyleBackColor = true;
            this.btnApply.Click += new System.EventHandler(this.btnApply_Click);
            //
            // txtBypass
            //
            this.txtBypass.AcceptsReturn = true;
            this.txtBypass.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtBypass.Location = new System.Drawing.Point(260, 262);
            this.txtBypass.Multiline = true;
            this.txtBypass.Name = "txtBypass";
            this.txtBypass.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtBypass.Size = new System.Drawing.Size(394, 106);
            this.txtBypass.TabIndex = 15;
            //
            // lblBypass
            //
            this.lblBypass.AutoSize = true;
            this.lblBypass.Location = new System.Drawing.Point(20, 265);
            this.lblBypass.Name = "lblBypass";
            this.lblBypass.Size = new System.Drawing.Size(207, 15);
            this.lblBypass.TabIndex = 14;
            this.lblBypass.Text = "Hosts to leave untouched, one per line";
            //
            // chkAutoStart
            //
            this.chkAutoStart.AutoSize = true;
            this.chkAutoStart.Location = new System.Drawing.Point(23, 224);
            this.chkAutoStart.Name = "chkAutoStart";
            this.chkAutoStart.Size = new System.Drawing.Size(245, 19);
            this.chkAutoStart.TabIndex = 13;
            this.chkAutoStart.Text = "Begin intercepting as soon as RAID opens";
            this.chkAutoStart.UseVisualStyleBackColor = true;
            //
            // chkStartWithWindows
            //
            this.chkStartWithWindows.AutoSize = true;
            this.chkStartWithWindows.Location = new System.Drawing.Point(23, 196);
            this.chkStartWithWindows.Name = "chkStartWithWindows";
            this.chkStartWithWindows.Size = new System.Drawing.Size(221, 19);
            this.chkStartWithWindows.TabIndex = 12;
            this.chkStartWithWindows.Text = "Start RAID when I sign in to Windows";
            this.chkStartWithWindows.UseVisualStyleBackColor = true;
            //
            // lblCertificate
            //
            this.lblCertificate.AutoSize = true;
            this.lblCertificate.ForeColor = System.Drawing.SystemColors.GrayText;
            this.lblCertificate.Location = new System.Drawing.Point(420, 161);
            this.lblCertificate.Name = "lblCertificate";
            this.lblCertificate.Size = new System.Drawing.Size(139, 15);
            this.lblCertificate.TabIndex = 11;
            this.lblCertificate.Text = "Certificate not installed";
            //
            // btnCertificate
            //
            this.btnCertificate.Location = new System.Drawing.Point(260, 155);
            this.btnCertificate.Name = "btnCertificate";
            this.btnCertificate.Size = new System.Drawing.Size(150, 27);
            this.btnCertificate.TabIndex = 10;
            this.btnCertificate.Text = "Install certificate";
            this.btnCertificate.UseVisualStyleBackColor = true;
            this.btnCertificate.Click += new System.EventHandler(this.btnCertificate_Click);
            //
            // chkHttps
            //
            this.chkHttps.AutoSize = true;
            this.chkHttps.Location = new System.Drawing.Point(23, 160);
            this.chkHttps.Name = "chkHttps";
            this.chkHttps.Size = new System.Drawing.Size(180, 19);
            this.chkHttps.TabIndex = 9;
            this.chkHttps.Text = "Accelerate HTTPS downloads";
            this.chkHttps.UseVisualStyleBackColor = true;
            //
            // btnBrowse
            //
            this.btnBrowse.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnBrowse.Location = new System.Drawing.Point(664, 120);
            this.btnBrowse.Name = "btnBrowse";
            this.btnBrowse.Size = new System.Drawing.Size(90, 25);
            this.btnBrowse.TabIndex = 8;
            this.btnBrowse.Text = "Browse";
            this.btnBrowse.UseVisualStyleBackColor = true;
            this.btnBrowse.Click += new System.EventHandler(this.btnBrowse_Click);
            //
            // txtAria2Path
            //
            this.txtAria2Path.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtAria2Path.Location = new System.Drawing.Point(260, 121);
            this.txtAria2Path.Name = "txtAria2Path";
            this.txtAria2Path.Size = new System.Drawing.Size(394, 23);
            this.txtAria2Path.TabIndex = 7;
            //
            // lblAria2Path
            //
            this.lblAria2Path.AutoSize = true;
            this.lblAria2Path.Location = new System.Drawing.Point(20, 124);
            this.lblAria2Path.Name = "lblAria2Path";
            this.lblAria2Path.Size = new System.Drawing.Size(215, 15);
            this.lblAria2Path.TabIndex = 6;
            this.lblAria2Path.Text = "aria2c location (blank for bundled)";
            //
            // numPort
            //
            this.numPort.Location = new System.Drawing.Point(260, 87);
            this.numPort.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
            this.numPort.Minimum = new decimal(new int[] {
            1024,
            0,
            0,
            0});
            this.numPort.Name = "numPort";
            this.numPort.Size = new System.Drawing.Size(90, 23);
            this.numPort.TabIndex = 5;
            this.numPort.Value = new decimal(new int[] {
            8877,
            0,
            0,
            0});
            //
            // lblPort
            //
            this.lblPort.AutoSize = true;
            this.lblPort.Location = new System.Drawing.Point(20, 89);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new System.Drawing.Size(93, 15);
            this.lblPort.TabIndex = 4;
            this.lblPort.Text = "Local proxy port";
            //
            // numMinSize
            //
            this.numMinSize.Location = new System.Drawing.Point(260, 53);
            this.numMinSize.Maximum = new decimal(new int[] {
            100000,
            0,
            0,
            0});
            this.numMinSize.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numMinSize.Name = "numMinSize";
            this.numMinSize.Size = new System.Drawing.Size(90, 23);
            this.numMinSize.TabIndex = 3;
            this.numMinSize.Value = new decimal(new int[] {
            5,
            0,
            0,
            0});
            //
            // lblMinSize
            //
            this.lblMinSize.AutoSize = true;
            this.lblMinSize.Location = new System.Drawing.Point(20, 55);
            this.lblMinSize.Name = "lblMinSize";
            this.lblMinSize.Size = new System.Drawing.Size(178, 15);
            this.lblMinSize.TabIndex = 2;
            this.lblMinSize.Text = "Accelerate files larger than (MB)";
            //
            // numStreams
            //
            this.numStreams.Location = new System.Drawing.Point(260, 19);
            this.numStreams.Maximum = new decimal(new int[] {
            16,
            0,
            0,
            0});
            this.numStreams.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.numStreams.Name = "numStreams";
            this.numStreams.Size = new System.Drawing.Size(90, 23);
            this.numStreams.TabIndex = 1;
            this.numStreams.Value = new decimal(new int[] {
            8,
            0,
            0,
            0});
            //
            // lblStreams
            //
            this.lblStreams.AutoSize = true;
            this.lblStreams.Location = new System.Drawing.Point(20, 21);
            this.lblStreams.Name = "lblStreams";
            this.lblStreams.Size = new System.Drawing.Size(203, 15);
            this.lblStreams.TabIndex = 0;
            this.lblStreams.Text = "Parallel streams per download (1 to 16)";
            //
            // tabLog
            //
            this.tabLog.Controls.Add(this.txtLog);
            this.tabLog.Location = new System.Drawing.Point(4, 24);
            this.tabLog.Name = "tabLog";
            this.tabLog.Padding = new System.Windows.Forms.Padding(3);
            this.tabLog.Size = new System.Drawing.Size(776, 439);
            this.tabLog.TabIndex = 2;
            this.tabLog.Text = "Log";
            this.tabLog.UseVisualStyleBackColor = true;
            //
            // txtLog
            //
            this.txtLog.BackColor = System.Drawing.SystemColors.Window;
            this.txtLog.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txtLog.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txtLog.Location = new System.Drawing.Point(3, 3);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtLog.Size = new System.Drawing.Size(770, 433);
            this.txtLog.TabIndex = 0;
            //
            // statusStrip
            //
            this.statusStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.lblTotals});
            this.statusStrip.Location = new System.Drawing.Point(0, 539);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new System.Drawing.Size(784, 22);
            this.statusStrip.TabIndex = 2;
            //
            // lblTotals
            //
            this.lblTotals.Name = "lblTotals";
            this.lblTotals.Size = new System.Drawing.Size(119, 17);
            this.lblTotals.Text = "No active downloads";
            //
            // notifyIcon
            //
            this.notifyIcon.ContextMenuStrip = this.trayMenu;
            this.notifyIcon.Text = "RAID";
            this.notifyIcon.Visible = true;
            this.notifyIcon.DoubleClick += new System.EventHandler(this.notifyIcon_DoubleClick);
            //
            // trayMenu
            //
            this.trayMenu.Items.AddRange(new System.Windows.Forms.ToolStripItem[] {
            this.menuOpen,
            this.menuToggle,
            this.menuSeparator,
            this.menuExit});
            this.trayMenu.Name = "trayMenu";
            this.trayMenu.Size = new System.Drawing.Size(170, 76);
            //
            // menuOpen
            //
            this.menuOpen.Name = "menuOpen";
            this.menuOpen.Size = new System.Drawing.Size(169, 22);
            this.menuOpen.Text = "Open RAID";
            this.menuOpen.Click += new System.EventHandler(this.menuOpen_Click);
            //
            // menuToggle
            //
            this.menuToggle.Name = "menuToggle";
            this.menuToggle.Size = new System.Drawing.Size(169, 22);
            this.menuToggle.Text = "Start interception";
            this.menuToggle.Click += new System.EventHandler(this.menuToggle_Click);
            //
            // menuSeparator
            //
            this.menuSeparator.Name = "menuSeparator";
            this.menuSeparator.Size = new System.Drawing.Size(166, 6);
            //
            // menuExit
            //
            this.menuExit.Name = "menuExit";
            this.menuExit.Size = new System.Drawing.Size(169, 22);
            this.menuExit.Text = "Exit";
            this.menuExit.Click += new System.EventHandler(this.menuExit_Click);
            //
            // uiTimer
            //
            this.uiTimer.Enabled = true;
            this.uiTimer.Interval = 500;
            this.uiTimer.Tick += new System.EventHandler(this.uiTimer_Tick);
            //
            // openFileDialog
            //
            this.openFileDialog.Filter = "aria2c|aria2c.exe|Programs|*.exe";
            this.openFileDialog.Title = "Locate aria2c.exe";
            //
            // MainForm
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(7F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(784, 561);
            this.Controls.Add(this.tabControl);
            this.Controls.Add(this.panelTop);
            this.Controls.Add(this.statusStrip);
            this.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.MinimumSize = new System.Drawing.Size(700, 560);
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "RAID  Redirect All Internet Downloads";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.Resize += new System.EventHandler(this.MainForm_Resize);
            this.panelTop.ResumeLayout(false);
            this.panelTop.PerformLayout();
            this.tabControl.ResumeLayout(false);
            this.tabDownloads.ResumeLayout(false);
            this.panelDownloadsBottom.ResumeLayout(false);
            this.tabSettings.ResumeLayout(false);
            this.tabSettings.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPort)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numMinSize)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.numStreams)).EndInit();
            this.tabLog.ResumeLayout(false);
            this.tabLog.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.trayMenu.ResumeLayout(false);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.Panel panelTop;
        private System.Windows.Forms.Button btnToggle;
        private System.Windows.Forms.Label lblDetail;
        private System.Windows.Forms.Label lblStatus;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabDownloads;
        private System.Windows.Forms.ListView lvDownloads;
        private System.Windows.Forms.ColumnHeader colFile;
        private System.Windows.Forms.ColumnHeader colSource;
        private System.Windows.Forms.ColumnHeader colSize;
        private System.Windows.Forms.ColumnHeader colProgress;
        private System.Windows.Forms.ColumnHeader colSpeed;
        private System.Windows.Forms.ColumnHeader colStreams;
        private System.Windows.Forms.ColumnHeader colStatus;
        private System.Windows.Forms.Panel panelDownloadsBottom;
        private System.Windows.Forms.Button btnClearFinished;
        private System.Windows.Forms.TabPage tabSettings;
        private System.Windows.Forms.Button btnApply;
        private System.Windows.Forms.TextBox txtBypass;
        private System.Windows.Forms.Label lblBypass;
        private System.Windows.Forms.CheckBox chkAutoStart;
        private System.Windows.Forms.CheckBox chkStartWithWindows;
        private System.Windows.Forms.Label lblCertificate;
        private System.Windows.Forms.Button btnCertificate;
        private System.Windows.Forms.CheckBox chkHttps;
        private System.Windows.Forms.Button btnBrowse;
        private System.Windows.Forms.TextBox txtAria2Path;
        private System.Windows.Forms.Label lblAria2Path;
        private System.Windows.Forms.NumericUpDown numPort;
        private System.Windows.Forms.Label lblPort;
        private System.Windows.Forms.NumericUpDown numMinSize;
        private System.Windows.Forms.Label lblMinSize;
        private System.Windows.Forms.NumericUpDown numStreams;
        private System.Windows.Forms.Label lblStreams;
        private System.Windows.Forms.TabPage tabLog;
        private System.Windows.Forms.TextBox txtLog;
        private System.Windows.Forms.StatusStrip statusStrip;
        private System.Windows.Forms.ToolStripStatusLabel lblTotals;
        private System.Windows.Forms.NotifyIcon notifyIcon;
        private System.Windows.Forms.ContextMenuStrip trayMenu;
        private System.Windows.Forms.ToolStripMenuItem menuOpen;
        private System.Windows.Forms.ToolStripMenuItem menuToggle;
        private System.Windows.Forms.ToolStripSeparator menuSeparator;
        private System.Windows.Forms.ToolStripMenuItem menuExit;
        private System.Windows.Forms.Timer uiTimer;
        private System.Windows.Forms.OpenFileDialog openFileDialog;
    }
}
