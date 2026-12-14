namespace Droute.Installer.Forms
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.panel1 = new System.Windows.Forms.Panel();
            this.panel2 = new System.Windows.Forms.Panel();
            this.uninstallButton = new Droute.Ui.DrButton();
            this.installButton = new Droute.Ui.DrButton();
            this.statusLabel = new System.Windows.Forms.Label();
            this.statusDot = new System.Windows.Forms.Label();
            this.sidebar = new Droute.Ui.DrTabControl();
            this.discordTab = new Droute.Ui.DrTabPage();
            this.migrationAlertPanel = new System.Windows.Forms.Panel();
            this.pictureBox2 = new System.Windows.Forms.PictureBox();
            this.migrationTitle = new System.Windows.Forms.Label();
            this.migrationDescription = new System.Windows.Forms.Label();
            this.migrationLink = new System.Windows.Forms.LinkLabel();
            this.discordInstallationGroup = new Droute.Ui.DrGroupBox();
            this.fixElectronFallback = new Droute.Ui.DrCheckBox();
            this.label2 = new System.Windows.Forms.Label();
            this.restartDiscordBeforeChanges = new Droute.Ui.DrCheckBox();
            this.label1 = new System.Windows.Forms.Label();
            this.includeSunbird = new Droute.Ui.DrCheckBox();
            this.label3 = new System.Windows.Forms.Label();
            this.customTarget = new Droute.Ui.DrRadioButton();
            this.label6 = new System.Windows.Forms.Label();
            this.standardTarget = new Droute.Ui.DrRadioButton();
            this.discordBranches = new Droute.Ui.DrDropDown();
            this.label4 = new System.Windows.Forms.Label();
            this.chooseDirectoryButton = new Droute.Ui.DrButton();
            this.customDiscordPath = new Droute.Ui.DrTextBox();
            this.proxyTab = new Droute.Ui.DrTabPage();
            this.applyProxySettings = new Droute.Ui.DrButton();
            this.proxyGroup = new Droute.Ui.DrGroupBox();
            this.restartDiscordOnProxyChange = new Droute.Ui.DrCheckBox();
            this.label7 = new System.Windows.Forms.Label();
            this.proxyAddress = new Droute.Ui.DrTextBox();
            this.proxyPort = new Droute.Ui.DrNumericUpDown();
            this.proxyPassword = new Droute.Ui.DrTextBox();
            this.proxyUser = new Droute.Ui.DrTextBox();
            this.label8 = new System.Windows.Forms.Label();
            this.proxyAuthentication = new Droute.Ui.DrCheckBox();
            this.integrationTab = new Droute.Ui.DrTabPage();
            this.integrationGroup = new Droute.Ui.DrGroupBox();
            this.replaceDiscordShortcuts = new Droute.Ui.DrRadioButton();
            this.label10 = new System.Windows.Forms.Label();
            this.launchDrunOnStartup = new Droute.Ui.DrCheckBox();
            this.label9 = new System.Windows.Forms.Label();
            this.createShortcuts = new Droute.Ui.DrRadioButton();
            this.aboutTab = new Droute.Ui.DrTabPage();
            this.aboutDescription = new System.Windows.Forms.Label();
            this.projectButton = new Droute.Ui.DrButton();
            this.releasesButton = new Droute.Ui.DrButton();
            this.licenseButton = new Droute.Ui.DrButton();
            this.aboutVersion = new System.Windows.Forms.Label();
            this.aboutTitle = new System.Windows.Forms.Label();
            this.pictureBox1 = new System.Windows.Forms.PictureBox();
            this.panel3 = new System.Windows.Forms.Panel();
            this.drouteStatus = new System.Windows.Forms.Label();
            this.label5 = new System.Windows.Forms.Label();
            this.integrationAlertPanel = new System.Windows.Forms.Panel();
            this.pictureBox3 = new System.Windows.Forms.PictureBox();
            this.integrationAlertTitle = new System.Windows.Forms.Label();
            this.integrationAlertDescription = new System.Windows.Forms.Label();
            this.panel1.SuspendLayout();
            this.panel2.SuspendLayout();
            this.sidebar.SuspendLayout();
            this.discordTab.SuspendLayout();
            this.migrationAlertPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox2)).BeginInit();
            this.discordInstallationGroup.SuspendLayout();
            this.proxyTab.SuspendLayout();
            this.proxyGroup.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.proxyPort)).BeginInit();
            this.integrationTab.SuspendLayout();
            this.integrationGroup.SuspendLayout();
            this.aboutTab.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).BeginInit();
            this.panel3.SuspendLayout();
            this.integrationAlertPanel.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox3)).BeginInit();
            this.SuspendLayout();
            // 
            // panel1
            // 
            this.panel1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(32)))), ((int)(((byte)(33)))), ((int)(((byte)(38)))));
            this.panel1.Controls.Add(this.panel2);
            this.panel1.Controls.Add(this.statusLabel);
            this.panel1.Controls.Add(this.statusDot);
            resources.ApplyResources(this.panel1, "panel1");
            this.panel1.Name = "panel1";
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.uninstallButton);
            this.panel2.Controls.Add(this.installButton);
            resources.ApplyResources(this.panel2, "panel2");
            this.panel2.Name = "panel2";
            // 
            // uninstallButton
            // 
            resources.ApplyResources(this.uninstallButton, "uninstallButton");
            this.uninstallButton.BorderColor = System.Drawing.Color.Empty;
            this.uninstallButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.uninstallButton.DisabledColor = System.Drawing.Color.Empty;
            this.uninstallButton.DisabledTextColor = System.Drawing.Color.Empty;
            this.uninstallButton.FocusColor = System.Drawing.Color.Empty;
            this.uninstallButton.HoverColor = System.Drawing.Color.Empty;
            this.uninstallButton.Name = "uninstallButton";
            this.uninstallButton.NormalColor = System.Drawing.Color.Empty;
            this.uninstallButton.PressedColor = System.Drawing.Color.Empty;
            this.uninstallButton.TextColor = System.Drawing.Color.Empty;
            this.uninstallButton.UseVisualStyleBackColor = false;
            this.uninstallButton.Variant = Droute.Ui.DrButtonVariant.Secondary;
            this.uninstallButton.Click += new System.EventHandler(this.uninstallButton_Click);
            // 
            // installButton
            // 
            resources.ApplyResources(this.installButton, "installButton");
            this.installButton.BorderColor = System.Drawing.Color.Empty;
            this.installButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.installButton.DisabledColor = System.Drawing.Color.Empty;
            this.installButton.DisabledTextColor = System.Drawing.Color.Empty;
            this.installButton.FocusColor = System.Drawing.Color.Empty;
            this.installButton.HoverColor = System.Drawing.Color.Empty;
            this.installButton.Name = "installButton";
            this.installButton.NormalColor = System.Drawing.Color.Empty;
            this.installButton.PressedColor = System.Drawing.Color.Empty;
            this.installButton.TextColor = System.Drawing.Color.Empty;
            this.installButton.UseVisualStyleBackColor = false;
            this.installButton.Click += new System.EventHandler(this.installButton_Click);
            // 
            // statusLabel
            // 
            this.statusLabel.AutoEllipsis = true;
            resources.ApplyResources(this.statusLabel, "statusLabel");
            this.statusLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(200)))), ((int)(((byte)(209)))));
            this.statusLabel.Name = "statusLabel";
            // 
            // statusDot
            // 
            resources.ApplyResources(this.statusDot, "statusDot");
            this.statusDot.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(200)))), ((int)(((byte)(209)))));
            this.statusDot.Name = "statusDot";
            // 
            // sidebar
            // 
            resources.ApplyResources(this.sidebar, "sidebar");
            this.sidebar.Controls.Add(this.discordTab);
            this.sidebar.Controls.Add(this.proxyTab);
            this.sidebar.Controls.Add(this.integrationTab);
            this.sidebar.Controls.Add(this.aboutTab);
            this.sidebar.IconSize = 20;
            this.sidebar.Multiline = true;
            this.sidebar.Name = "sidebar";
            this.sidebar.SelectedIndex = 0;
            this.sidebar.SizeMode = System.Windows.Forms.TabSizeMode.Fixed;
            // 
            // discordTab
            // 
            this.discordTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(43)))), ((int)(((byte)(48)))));
            this.discordTab.Controls.Add(this.migrationAlertPanel);
            this.discordTab.Controls.Add(this.discordInstallationGroup);
            this.discordTab.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.discordTab.Image = ((System.Drawing.Image)(resources.GetObject("discordTab.Image")));
            resources.ApplyResources(this.discordTab, "discordTab");
            this.discordTab.Name = "discordTab";
            // 
            // migrationAlertPanel
            // 
            resources.ApplyResources(this.migrationAlertPanel, "migrationAlertPanel");
            this.migrationAlertPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.migrationAlertPanel.Controls.Add(this.pictureBox2);
            this.migrationAlertPanel.Controls.Add(this.migrationTitle);
            this.migrationAlertPanel.Controls.Add(this.migrationDescription);
            this.migrationAlertPanel.Controls.Add(this.migrationLink);
            this.migrationAlertPanel.Name = "migrationAlertPanel";
            // 
            // pictureBox2
            // 
            resources.ApplyResources(this.pictureBox2, "pictureBox2");
            this.pictureBox2.Name = "pictureBox2";
            this.pictureBox2.TabStop = false;
            // 
            // migrationTitle
            // 
            resources.ApplyResources(this.migrationTitle, "migrationTitle");
            this.migrationTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.migrationTitle.Name = "migrationTitle";
            // 
            // migrationDescription
            // 
            this.migrationDescription.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(200)))), ((int)(((byte)(209)))));
            resources.ApplyResources(this.migrationDescription, "migrationDescription");
            this.migrationDescription.Name = "migrationDescription";
            // 
            // migrationLink
            // 
            this.migrationLink.ActiveLinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(185)))), ((int)(((byte)(200)))), ((int)(((byte)(255)))));
            this.migrationLink.LinkColor = System.Drawing.Color.FromArgb(((int)(((byte)(135)))), ((int)(((byte)(160)))), ((int)(((byte)(255)))));
            resources.ApplyResources(this.migrationLink, "migrationLink");
            this.migrationLink.Name = "migrationLink";
            this.migrationLink.TabStop = true;
            this.migrationLink.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.migrationLink_LinkClicked);
            // 
            // discordInstallationGroup
            // 
            resources.ApplyResources(this.discordInstallationGroup, "discordInstallationGroup");
            this.discordInstallationGroup.BackColor = System.Drawing.Color.Transparent;
            this.discordInstallationGroup.Controls.Add(this.fixElectronFallback);
            this.discordInstallationGroup.Controls.Add(this.label2);
            this.discordInstallationGroup.Controls.Add(this.restartDiscordBeforeChanges);
            this.discordInstallationGroup.Controls.Add(this.label1);
            this.discordInstallationGroup.Controls.Add(this.includeSunbird);
            this.discordInstallationGroup.Controls.Add(this.label3);
            this.discordInstallationGroup.Controls.Add(this.customTarget);
            this.discordInstallationGroup.Controls.Add(this.label6);
            this.discordInstallationGroup.Controls.Add(this.standardTarget);
            this.discordInstallationGroup.Controls.Add(this.discordBranches);
            this.discordInstallationGroup.Controls.Add(this.label4);
            this.discordInstallationGroup.Controls.Add(this.chooseDirectoryButton);
            this.discordInstallationGroup.Controls.Add(this.customDiscordPath);
            this.discordInstallationGroup.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.discordInstallationGroup.Name = "discordInstallationGroup";
            this.discordInstallationGroup.TabStop = false;
            // 
            // fixElectronFallback
            // 
            this.fixElectronFallback.BackColor = System.Drawing.Color.Transparent;
            this.fixElectronFallback.Checked = true;
            this.fixElectronFallback.CheckState = System.Windows.Forms.CheckState.Checked;
            resources.ApplyResources(this.fixElectronFallback, "fixElectronFallback");
            this.fixElectronFallback.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.fixElectronFallback.Name = "fixElectronFallback";
            this.fixElectronFallback.UseVisualStyleBackColor = false;
            this.fixElectronFallback.CheckedChanged += new System.EventHandler(this.fixElectronFallback_CheckedChanged);
            // 
            // label2
            // 
            resources.ApplyResources(this.label2, "label2");
            this.label2.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label2.Name = "label2";
            // 
            // restartDiscordBeforeChanges
            // 
            this.restartDiscordBeforeChanges.BackColor = System.Drawing.Color.Transparent;
            resources.ApplyResources(this.restartDiscordBeforeChanges, "restartDiscordBeforeChanges");
            this.restartDiscordBeforeChanges.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.restartDiscordBeforeChanges.Name = "restartDiscordBeforeChanges";
            this.restartDiscordBeforeChanges.UseVisualStyleBackColor = false;
            this.restartDiscordBeforeChanges.CheckedChanged += new System.EventHandler(this.restartDiscordBeforeChanges_CheckedChanged);
            // 
            // label1
            // 
            resources.ApplyResources(this.label1, "label1");
            this.label1.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label1.Name = "label1";
            // 
            // includeSunbird
            // 
            this.includeSunbird.BackColor = System.Drawing.Color.Transparent;
            resources.ApplyResources(this.includeSunbird, "includeSunbird");
            this.includeSunbird.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.includeSunbird.Name = "includeSunbird";
            this.includeSunbird.UseVisualStyleBackColor = false;
            this.includeSunbird.CheckedChanged += new System.EventHandler(this.includeSunbird_CheckedChanged);
            // 
            // label3
            // 
            resources.ApplyResources(this.label3, "label3");
            this.label3.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label3.Name = "label3";
            // 
            // customTarget
            // 
            this.customTarget.BackColor = System.Drawing.Color.Transparent;
            resources.ApplyResources(this.customTarget, "customTarget");
            this.customTarget.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.customTarget.Name = "customTarget";
            this.customTarget.UseVisualStyleBackColor = false;
            this.customTarget.CheckedChanged += new System.EventHandler(this.customTarget_CheckedChanged);
            // 
            // label6
            // 
            resources.ApplyResources(this.label6, "label6");
            this.label6.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label6.Name = "label6";
            // 
            // standardTarget
            // 
            this.standardTarget.BackColor = System.Drawing.Color.Transparent;
            this.standardTarget.Checked = true;
            resources.ApplyResources(this.standardTarget, "standardTarget");
            this.standardTarget.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.standardTarget.Name = "standardTarget";
            this.standardTarget.TabStop = true;
            this.standardTarget.UseVisualStyleBackColor = false;
            this.standardTarget.CheckedChanged += new System.EventHandler(this.standardTarget_CheckedChanged);
            // 
            // discordBranches
            // 
            resources.ApplyResources(this.discordBranches, "discordBranches");
            this.discordBranches.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.discordBranches.DrawMode = System.Windows.Forms.DrawMode.OwnerDrawFixed;
            this.discordBranches.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.discordBranches.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.discordBranches.FormattingEnabled = true;
            this.discordBranches.Items.AddRange(new object[] {
            resources.GetString("discordBranches.Items"),
            resources.GetString("discordBranches.Items1")});
            this.discordBranches.Name = "discordBranches";
            this.discordBranches.SelectionChangeCommitted += new System.EventHandler(this.discordBranches_SelectionChangeCommitted);
            // 
            // label4
            // 
            resources.ApplyResources(this.label4, "label4");
            this.label4.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label4.Name = "label4";
            // 
            // chooseDirectoryButton
            // 
            resources.ApplyResources(this.chooseDirectoryButton, "chooseDirectoryButton");
            this.chooseDirectoryButton.BorderColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.DisabledColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.DisabledTextColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.FocusColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.HoverColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.IconOnly = true;
            this.chooseDirectoryButton.Name = "chooseDirectoryButton";
            this.chooseDirectoryButton.NormalColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.PressedColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.TextColor = System.Drawing.Color.Empty;
            this.chooseDirectoryButton.UseVisualStyleBackColor = false;
            this.chooseDirectoryButton.Variant = Droute.Ui.DrButtonVariant.Secondary;
            this.chooseDirectoryButton.Click += new System.EventHandler(this.chooseDirectoryButton_Click);
            // 
            // customDiscordPath
            // 
            resources.ApplyResources(this.customDiscordPath, "customDiscordPath");
            this.customDiscordPath.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.customDiscordPath.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(120)))), ((int)(((byte)(120)))), ((int)(((byte)(120)))));
            this.customDiscordPath.Name = "customDiscordPath";
            this.customDiscordPath.ReadOnly = true;
            // 
            // proxyTab
            // 
            this.proxyTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(43)))), ((int)(((byte)(48)))));
            this.proxyTab.Controls.Add(this.applyProxySettings);
            this.proxyTab.Controls.Add(this.proxyGroup);
            this.proxyTab.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyTab.Image = ((System.Drawing.Image)(resources.GetObject("proxyTab.Image")));
            resources.ApplyResources(this.proxyTab, "proxyTab");
            this.proxyTab.Name = "proxyTab";
            // 
            // applyProxySettings
            // 
            resources.ApplyResources(this.applyProxySettings, "applyProxySettings");
            this.applyProxySettings.BorderColor = System.Drawing.Color.Empty;
            this.applyProxySettings.DisabledBorderColor = System.Drawing.Color.Empty;
            this.applyProxySettings.DisabledColor = System.Drawing.Color.Empty;
            this.applyProxySettings.DisabledTextColor = System.Drawing.Color.Empty;
            this.applyProxySettings.FocusColor = System.Drawing.Color.Empty;
            this.applyProxySettings.HoverColor = System.Drawing.Color.Empty;
            this.applyProxySettings.Name = "applyProxySettings";
            this.applyProxySettings.NormalColor = System.Drawing.Color.Empty;
            this.applyProxySettings.PressedColor = System.Drawing.Color.Empty;
            this.applyProxySettings.TextColor = System.Drawing.Color.Empty;
            this.applyProxySettings.UseVisualStyleBackColor = false;
            this.applyProxySettings.Click += new System.EventHandler(this.applyProxySettings_Click);
            // 
            // proxyGroup
            // 
            resources.ApplyResources(this.proxyGroup, "proxyGroup");
            this.proxyGroup.BackColor = System.Drawing.Color.Transparent;
            this.proxyGroup.Controls.Add(this.restartDiscordOnProxyChange);
            this.proxyGroup.Controls.Add(this.label7);
            this.proxyGroup.Controls.Add(this.proxyAddress);
            this.proxyGroup.Controls.Add(this.proxyPort);
            this.proxyGroup.Controls.Add(this.proxyPassword);
            this.proxyGroup.Controls.Add(this.proxyUser);
            this.proxyGroup.Controls.Add(this.label8);
            this.proxyGroup.Controls.Add(this.proxyAuthentication);
            this.proxyGroup.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyGroup.Name = "proxyGroup";
            this.proxyGroup.TabStop = false;
            // 
            // restartDiscordOnProxyChange
            // 
            this.restartDiscordOnProxyChange.BackColor = System.Drawing.Color.Transparent;
            this.restartDiscordOnProxyChange.Checked = true;
            this.restartDiscordOnProxyChange.CheckState = System.Windows.Forms.CheckState.Checked;
            resources.ApplyResources(this.restartDiscordOnProxyChange, "restartDiscordOnProxyChange");
            this.restartDiscordOnProxyChange.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.restartDiscordOnProxyChange.Name = "restartDiscordOnProxyChange";
            this.restartDiscordOnProxyChange.UseVisualStyleBackColor = false;
            // 
            // label7
            // 
            resources.ApplyResources(this.label7, "label7");
            this.label7.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label7.Name = "label7";
            // 
            // proxyAddress
            // 
            resources.ApplyResources(this.proxyAddress, "proxyAddress");
            this.proxyAddress.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.proxyAddress.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyAddress.Name = "proxyAddress";
            // 
            // proxyPort
            // 
            resources.ApplyResources(this.proxyPort, "proxyPort");
            this.proxyPort.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.proxyPort.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyPort.Maximum = new decimal(new int[] {
            65535,
            0,
            0,
            0});
            this.proxyPort.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.proxyPort.Name = "proxyPort";
            this.proxyPort.Value = new decimal(new int[] {
            1080,
            0,
            0,
            0});
            // 
            // proxyPassword
            // 
            resources.ApplyResources(this.proxyPassword, "proxyPassword");
            this.proxyPassword.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.proxyPassword.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyPassword.Name = "proxyPassword";
            this.proxyPassword.UseSystemPasswordChar = true;
            // 
            // proxyUser
            // 
            resources.ApplyResources(this.proxyUser, "proxyUser");
            this.proxyUser.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.proxyUser.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyUser.Name = "proxyUser";
            // 
            // label8
            // 
            resources.ApplyResources(this.label8, "label8");
            this.label8.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label8.Name = "label8";
            // 
            // proxyAuthentication
            // 
            this.proxyAuthentication.BackColor = System.Drawing.Color.Transparent;
            resources.ApplyResources(this.proxyAuthentication, "proxyAuthentication");
            this.proxyAuthentication.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.proxyAuthentication.Name = "proxyAuthentication";
            this.proxyAuthentication.UseVisualStyleBackColor = false;
            this.proxyAuthentication.CheckedChanged += new System.EventHandler(this.proxyAuthentication_CheckedChanged);
            // 
            // integrationTab
            // 
            this.integrationTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(43)))), ((int)(((byte)(48)))));
            this.integrationTab.Controls.Add(this.integrationAlertPanel);
            this.integrationTab.Controls.Add(this.integrationGroup);
            this.integrationTab.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.integrationTab.Image = ((System.Drawing.Image)(resources.GetObject("integrationTab.Image")));
            resources.ApplyResources(this.integrationTab, "integrationTab");
            this.integrationTab.Name = "integrationTab";
            // 
            // integrationGroup
            // 
            resources.ApplyResources(this.integrationGroup, "integrationGroup");
            this.integrationGroup.BackColor = System.Drawing.Color.Transparent;
            this.integrationGroup.Controls.Add(this.replaceDiscordShortcuts);
            this.integrationGroup.Controls.Add(this.label10);
            this.integrationGroup.Controls.Add(this.launchDrunOnStartup);
            this.integrationGroup.Controls.Add(this.label9);
            this.integrationGroup.Controls.Add(this.createShortcuts);
            this.integrationGroup.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.integrationGroup.Name = "integrationGroup";
            this.integrationGroup.TabStop = false;
            // 
            // replaceDiscordShortcuts
            // 
            resources.ApplyResources(this.replaceDiscordShortcuts, "replaceDiscordShortcuts");
            this.replaceDiscordShortcuts.BackColor = System.Drawing.Color.Transparent;
            this.replaceDiscordShortcuts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.replaceDiscordShortcuts.Name = "replaceDiscordShortcuts";
            this.replaceDiscordShortcuts.UseVisualStyleBackColor = false;
            this.replaceDiscordShortcuts.CheckedChanged += new System.EventHandler(this.replaceDiscordShortcuts_CheckedChanged);
            // 
            // label10
            // 
            resources.ApplyResources(this.label10, "label10");
            this.label10.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label10.Name = "label10";
            // 
            // launchDrunOnStartup
            // 
            resources.ApplyResources(this.launchDrunOnStartup, "launchDrunOnStartup");
            this.launchDrunOnStartup.BackColor = System.Drawing.Color.Transparent;
            this.launchDrunOnStartup.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.launchDrunOnStartup.Name = "launchDrunOnStartup";
            this.launchDrunOnStartup.UseVisualStyleBackColor = false;
            this.launchDrunOnStartup.CheckedChanged += new System.EventHandler(this.launchDrunOnStartup_CheckedChanged);
            // 
            // label9
            // 
            resources.ApplyResources(this.label9, "label9");
            this.label9.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(221)))), ((int)(((byte)(221)))), ((int)(((byte)(221)))));
            this.label9.Name = "label9";
            // 
            // createShortcuts
            // 
            resources.ApplyResources(this.createShortcuts, "createShortcuts");
            this.createShortcuts.BackColor = System.Drawing.Color.Transparent;
            this.createShortcuts.Checked = true;
            this.createShortcuts.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.createShortcuts.Name = "createShortcuts";
            this.createShortcuts.TabStop = true;
            this.createShortcuts.UseVisualStyleBackColor = false;
            // 
            // aboutTab
            // 
            this.aboutTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(41)))), ((int)(((byte)(43)))), ((int)(((byte)(48)))));
            this.aboutTab.Controls.Add(this.aboutDescription);
            this.aboutTab.Controls.Add(this.projectButton);
            this.aboutTab.Controls.Add(this.releasesButton);
            this.aboutTab.Controls.Add(this.licenseButton);
            this.aboutTab.Controls.Add(this.aboutVersion);
            this.aboutTab.Controls.Add(this.aboutTitle);
            this.aboutTab.Controls.Add(this.pictureBox1);
            this.aboutTab.Controls.Add(this.panel3);
            this.aboutTab.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.aboutTab.Image = ((System.Drawing.Image)(resources.GetObject("aboutTab.Image")));
            resources.ApplyResources(this.aboutTab, "aboutTab");
            this.aboutTab.Name = "aboutTab";
            // 
            // aboutDescription
            // 
            resources.ApplyResources(this.aboutDescription, "aboutDescription");
            this.aboutDescription.Name = "aboutDescription";
            // 
            // projectButton
            // 
            this.projectButton.BorderColor = System.Drawing.Color.Empty;
            this.projectButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.projectButton.DisabledColor = System.Drawing.Color.Empty;
            this.projectButton.DisabledTextColor = System.Drawing.Color.Empty;
            resources.ApplyResources(this.projectButton, "projectButton");
            this.projectButton.FocusColor = System.Drawing.Color.Empty;
            this.projectButton.HoverColor = System.Drawing.Color.Empty;
            this.projectButton.Name = "projectButton";
            this.projectButton.NormalColor = System.Drawing.Color.Empty;
            this.projectButton.PressedColor = System.Drawing.Color.Empty;
            this.projectButton.TextColor = System.Drawing.Color.Empty;
            this.projectButton.UseVisualStyleBackColor = false;
            this.projectButton.Click += new System.EventHandler(this.projectButton_Click);
            // 
            // releasesButton
            // 
            this.releasesButton.BorderColor = System.Drawing.Color.Empty;
            this.releasesButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.releasesButton.DisabledColor = System.Drawing.Color.Empty;
            this.releasesButton.DisabledTextColor = System.Drawing.Color.Empty;
            resources.ApplyResources(this.releasesButton, "releasesButton");
            this.releasesButton.FocusColor = System.Drawing.Color.Empty;
            this.releasesButton.HoverColor = System.Drawing.Color.Empty;
            this.releasesButton.Name = "releasesButton";
            this.releasesButton.NormalColor = System.Drawing.Color.Empty;
            this.releasesButton.PressedColor = System.Drawing.Color.Empty;
            this.releasesButton.TextColor = System.Drawing.Color.Empty;
            this.releasesButton.UseVisualStyleBackColor = false;
            this.releasesButton.Variant = Droute.Ui.DrButtonVariant.Secondary;
            this.releasesButton.Click += new System.EventHandler(this.releasesButton_Click);
            // 
            // licenseButton
            // 
            this.licenseButton.BorderColor = System.Drawing.Color.Empty;
            this.licenseButton.DisabledBorderColor = System.Drawing.Color.Empty;
            this.licenseButton.DisabledColor = System.Drawing.Color.Empty;
            this.licenseButton.DisabledTextColor = System.Drawing.Color.Empty;
            resources.ApplyResources(this.licenseButton, "licenseButton");
            this.licenseButton.FocusColor = System.Drawing.Color.Empty;
            this.licenseButton.HoverColor = System.Drawing.Color.Empty;
            this.licenseButton.Name = "licenseButton";
            this.licenseButton.NormalColor = System.Drawing.Color.Empty;
            this.licenseButton.PressedColor = System.Drawing.Color.Empty;
            this.licenseButton.TextColor = System.Drawing.Color.Empty;
            this.licenseButton.UseVisualStyleBackColor = false;
            this.licenseButton.Variant = Droute.Ui.DrButtonVariant.Secondary;
            this.licenseButton.Click += new System.EventHandler(this.licenseButton_Click);
            // 
            // aboutVersion
            // 
            resources.ApplyResources(this.aboutVersion, "aboutVersion");
            this.aboutVersion.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(200)))), ((int)(((byte)(209)))));
            this.aboutVersion.Name = "aboutVersion";
            // 
            // aboutTitle
            // 
            resources.ApplyResources(this.aboutTitle, "aboutTitle");
            this.aboutTitle.Name = "aboutTitle";
            // 
            // pictureBox1
            // 
            resources.ApplyResources(this.pictureBox1, "pictureBox1");
            this.pictureBox1.Name = "pictureBox1";
            this.pictureBox1.TabStop = false;
            // 
            // panel3
            // 
            resources.ApplyResources(this.panel3, "panel3");
            this.panel3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(52)))), ((int)(((byte)(54)))), ((int)(((byte)(61)))));
            this.panel3.Controls.Add(this.drouteStatus);
            this.panel3.Controls.Add(this.label5);
            this.panel3.Name = "panel3";
            // 
            // drouteStatus
            // 
            resources.ApplyResources(this.drouteStatus, "drouteStatus");
            this.drouteStatus.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(200)))), ((int)(((byte)(200)))), ((int)(((byte)(200)))));
            this.drouteStatus.Name = "drouteStatus";
            // 
            // label5
            // 
            resources.ApplyResources(this.label5, "label5");
            this.label5.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(242)))), ((int)(((byte)(242)))));
            this.label5.Name = "label5";
            // 
            // integrationAlertPanel
            // 
            resources.ApplyResources(this.integrationAlertPanel, "integrationAlertPanel");
            this.integrationAlertPanel.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this.integrationAlertPanel.Controls.Add(this.pictureBox3);
            this.integrationAlertPanel.Controls.Add(this.integrationAlertTitle);
            this.integrationAlertPanel.Controls.Add(this.integrationAlertDescription);
            this.integrationAlertPanel.Name = "integrationAlertPanel";
            // 
            // pictureBox3
            // 
            resources.ApplyResources(this.pictureBox3, "pictureBox3");
            this.pictureBox3.Name = "pictureBox3";
            this.pictureBox3.TabStop = false;
            // 
            // integrationAlertTitle
            // 
            resources.ApplyResources(this.integrationAlertTitle, "integrationAlertTitle");
            this.integrationAlertTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.integrationAlertTitle.Name = "integrationAlertTitle";
            // 
            // integrationAlertDescription
            // 
            this.integrationAlertDescription.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(196)))), ((int)(((byte)(200)))), ((int)(((byte)(209)))));
            resources.ApplyResources(this.integrationAlertDescription, "integrationAlertDescription");
            this.integrationAlertDescription.Name = "integrationAlertDescription";
            // 
            // MainForm
            // 
            resources.ApplyResources(this, "$this");
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(25)))), ((int)(((byte)(26)))), ((int)(((byte)(29)))));
            this.Controls.Add(this.sidebar);
            this.Controls.Add(this.panel1);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(242)))), ((int)(((byte)(243)))), ((int)(((byte)(245)))));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.Load += new System.EventHandler(this.MainForm_Load);
            this.panel1.ResumeLayout(false);
            this.panel2.ResumeLayout(false);
            this.sidebar.ResumeLayout(false);
            this.discordTab.ResumeLayout(false);
            this.migrationAlertPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox2)).EndInit();
            this.discordInstallationGroup.ResumeLayout(false);
            this.discordInstallationGroup.PerformLayout();
            this.proxyTab.ResumeLayout(false);
            this.proxyGroup.ResumeLayout(false);
            this.proxyGroup.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.proxyPort)).EndInit();
            this.integrationTab.ResumeLayout(false);
            this.integrationGroup.ResumeLayout(false);
            this.integrationGroup.PerformLayout();
            this.aboutTab.ResumeLayout(false);
            this.aboutTab.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox1)).EndInit();
            this.panel3.ResumeLayout(false);
            this.panel3.PerformLayout();
            this.integrationAlertPanel.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictureBox3)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private Droute.Ui.DrTabControl sidebar;
        private System.Windows.Forms.Panel panel1;
        private Droute.Ui.DrTabPage discordTab;
        private Droute.Ui.DrTabPage proxyTab;
        private System.Windows.Forms.Label statusDot;
        private System.Windows.Forms.Label statusLabel;
        private Droute.Ui.DrButton installButton;
        private System.Windows.Forms.Panel panel2;
        private Droute.Ui.DrButton uninstallButton;
        private Droute.Ui.DrGroupBox discordInstallationGroup;
        private Droute.Ui.DrDropDown discordBranches;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label label4;
        private Droute.Ui.DrTextBox customDiscordPath;
        private Droute.Ui.DrButton chooseDirectoryButton;
        private System.Windows.Forms.Label label6;
        private Ui.DrRadioButton customTarget;
        private Ui.DrRadioButton standardTarget;
        private Ui.DrGroupBox proxyGroup;
        private System.Windows.Forms.Label label7;
        private Ui.DrTextBox proxyAddress;
        private System.Windows.Forms.Label label8;
        private Ui.DrNumericUpDown proxyPort;
        private Ui.DrCheckBox proxyAuthentication;
        private Ui.DrTextBox proxyUser;
        private Ui.DrTextBox proxyPassword;
        private Ui.DrCheckBox restartDiscordOnProxyChange;
        private Ui.DrButton applyProxySettings;
        private Ui.DrTabPage integrationTab;
        private System.Windows.Forms.Label aboutDescription;
        private Droute.Ui.DrButton projectButton;
        private Droute.Ui.DrButton releasesButton;
        private Droute.Ui.DrButton licenseButton;
        private Ui.DrTabPage aboutTab;
        private System.Windows.Forms.Panel panel3;
        private System.Windows.Forms.Label drouteStatus;
        private System.Windows.Forms.Label label5;
        private Ui.DrCheckBox includeSunbird;
        private Ui.DrGroupBox integrationGroup;
        private Ui.DrRadioButton createShortcuts;
        private Ui.DrCheckBox launchDrunOnStartup;
        private System.Windows.Forms.Label label9;
        private System.Windows.Forms.Label label10;
        private Ui.DrRadioButton replaceDiscordShortcuts;
        private System.Windows.Forms.PictureBox pictureBox1;
        private System.Windows.Forms.Label aboutTitle;
        private System.Windows.Forms.Label aboutVersion;
        private System.Windows.Forms.Label label1;
        private Ui.DrCheckBox restartDiscordBeforeChanges;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label migrationTitle;
        private System.Windows.Forms.Label migrationDescription;
        private System.Windows.Forms.LinkLabel migrationLink;
        private System.Windows.Forms.Panel migrationAlertPanel;
        private System.Windows.Forms.PictureBox pictureBox2;
        private Ui.DrCheckBox fixElectronFallback;
        private System.Windows.Forms.Panel integrationAlertPanel;
        private System.Windows.Forms.PictureBox pictureBox3;
        private System.Windows.Forms.Label integrationAlertTitle;
        private System.Windows.Forms.Label integrationAlertDescription;
    }
}
