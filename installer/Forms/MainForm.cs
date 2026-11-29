using Droute.Core.Discord;
using Droute.Installer.Classes;
using Droute.Installer.Properties;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace Droute.Installer.Forms
{
    public partial class MainForm : Form
    {
        private ProxySettings _cfg = null;

        internal bool RestartForLanguageChange { get; private set; }
        internal (string Host, decimal Port, string User, string Password, bool Authentication)? ProxyDraft { get; set; }

        public MainForm()
        {
            InitializeComponent();
            InitializeLanguageOptions();

            _cfg = new ProxySettings(false);

            try
            {
                _cfg.Load();
                _cfg.Validate();
            }
            catch (Exception ex)
            {
                MessageBox.Show(string.Format(Resources.ResourceManager.GetString("ConfigurationLoadDetails"), ex.Message), Resources.ResourceManager.GetString("ConfigurationLoadError"),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                _cfg = new ProxySettings(false);
            }
        }

        private void InitializeLanguageOptions()
        {
            var language = Settings.Default.InterfaceLanguage;
            var selected = language == "en" ? enRadioButton :
                language == "ru" ? ruRadioButton :
                language == "zh-Hans" ? zhRadioButton : systemLanguageRadioButton;

            selected.Checked = true;

            foreach (var button in new[] { enRadioButton, ruRadioButton, zhRadioButton, systemLanguageRadioButton })
            {
                button.CheckedChanged += (sender, args) =>
                {
                    if (!button.Checked || RestartForLanguageChange)
                        return;

                    Settings.Default.InterfaceLanguage = (string)button.Tag;
                    Settings.Default.Save();

                    ProxyDraft = (hostTextBox.Text, portNumeric.Value, userTextBox.Text, passwordTextBox.Text, authCheckBox.Checked);
                    RestartForLanguageChange = true;
                    BeginInvoke(new Action(Close));
                };
            }
        }

        private void authCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            authPanel.Enabled = authCheckBox.Checked;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            #region [ proxy settings ]

            hostTextBox.Text = _cfg.Host;
            portNumeric.Value = _cfg.Port;
            userTextBox.Text = _cfg.User;
            passwordTextBox.Text = _cfg.Password;

            #endregion

            if (string.IsNullOrEmpty(_cfg.User) && string.IsNullOrEmpty(_cfg.Password))
                authCheckBox.Checked = false;

            if (ProxyDraft.HasValue)
            {
                var draft = ProxyDraft.Value;
                hostTextBox.Text = draft.Host;
                portNumeric.Value = draft.Port;
                userTextBox.Text = draft.User;
                passwordTextBox.Text = draft.Password;
                authCheckBox.Checked = draft.Authentication;
                tabControl.SelectedTab = tabPage2;
            }

            this.LoadDiscordActionSettings();

            #region [ version ]

            var versionInfo = new Version(Application.ProductVersion);
            versionLabel.Text = $"v. {versionInfo.Major}.{versionInfo.Minor}.{versionInfo.Build}";

            #endregion

            #region [ discord branches ]

            branchesComboBox.Items.Clear();
            branchesComboBox.DropDownStyle = ComboBoxStyle.DropDownList;

            var availableBranches = Discord.GetInstalledBranches();
            foreach (var branch in availableBranches)
                branchesComboBox.Items.Add(branch);

            if (branchesComboBox.Items.Count == 0)
                branchesComboBox.Items.Add(DiscordBranch.Stable);

            UpdateTargetControls();
            branchesComboBox.SelectionChangeCommitted += (control, args) =>
            {
                Settings.Default.SelectedDiscordBranch = GetSelectedBranch().ToString();
                Settings.Default.Save();
            };

            #endregion
        }

        private void applyCfgButton_Click(object sender, EventArgs e)
        {
            if (!this.SaveSettings())
                return;

            try
            {
                if (Settings.Default.RestartDiscordOnProxyChange && TryGetCustomInstallation(out var installation))
                {
                    DiscordBranch branch = installation?.Branch ?? GetSelectedBranch();
                    if (Discord.IsRunning(branch, installation?.RootDirectory))
                        this.RestartDiscord(branch, installation?.RootDirectory);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Resources.ResourceManager.GetString("DiscordRestartError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            MessageBox.Show(Resources.ResourceManager.GetString("ConfigurationApplied"),
                Resources.ResourceManager.GetString("ApplyConfigurationTitle"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void discordActionsCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Default.ManageDiscordDuringPatch = autoRestartPatchCheckbox.Checked;
            Settings.Default.RestartDiscordOnProxyChange = autoRestartConfigCheckbox.Checked;
            Settings.Default.Save();
        }

        private void repoLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/snowluwu/droute");
        }

        private void licenseLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/snowluwu/droute/blob/master/LICENSE");
        }

        private void inspiredLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Process.Start("https://github.com/runetfreedom/force-proxy");
        }

        private void openLogsButton_Click(object sender, EventArgs e)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(localAppData))
                    throw new DirectoryNotFoundException("LocalAppData is unavailable.");

                if (!TryGetCustomInstallation(out var installation))
                    return;

                string branch = (installation?.Branch ?? GetSelectedBranch()).ToString().ToLowerInvariant();
                string path = Path.Combine(localAppData, "droute", "logs", branch);
                Directory.CreateDirectory(path);
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"error opening logs folder: {ex}");
                MessageBox.Show(string.Format(Resources.ResourceManager.GetString("OpenLogsError"), ex.Message),
                    Resources.ResourceManager.GetString("LogsTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void installPatchButton_Click(object sender, EventArgs e)
        {
            if (!this.SaveSettings())
                return;

            this.HandleAction(PatchForm.PatchAction.Install);
        }

        private void removePatchButton_Click(object sender, EventArgs e)
            => this.HandleAction(PatchForm.PatchAction.Uninstall);

        private bool SaveSettings()
        {
            try
            {
                _cfg.Host = hostTextBox.Text.Trim();
                _cfg.Port = (int)portNumeric.Value;
                _cfg.User = authCheckBox.Checked ? userTextBox.Text : string.Empty;
                _cfg.Password = authCheckBox.Checked ? passwordTextBox.Text : string.Empty;
                _cfg.Save();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Resources.ResourceManager.GetString("ConfigurationTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void HandleAction(PatchForm.PatchAction action)
        {
            if (!TryGetCustomInstallation(out var installation))
                return;

            DiscordBranch branch = installation?.Branch ?? GetSelectedBranch();
            string root = installation?.RootDirectory;
            bool restartDiscord;

            try
            {
                restartDiscord = action == PatchForm.PatchAction.Install &&
                    Settings.Default.ManageDiscordDuringPatch && Discord.IsRunning(branch, root);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, Resources.ResourceManager.GetString("DiscordProcessCheckError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Settings.Default.ManageDiscordDuringPatch && !this.CloseDiscord(branch, root))
                return;

            using (var frm = new PatchForm(action, branch, installation))
            {
                frm.ShowDialog(this);

                if (restartDiscord)
                    this.LaunchDiscord(branch, root);
            }
        }

        private void LoadDiscordActionSettings()
        {
            autoRestartPatchCheckbox.CheckedChanged -= discordActionsCheckbox_CheckedChanged;
            autoRestartConfigCheckbox.CheckedChanged -= discordActionsCheckbox_CheckedChanged;

            autoRestartPatchCheckbox.Checked = Settings.Default.ManageDiscordDuringPatch;
            autoRestartConfigCheckbox.Checked = Settings.Default.RestartDiscordOnProxyChange;

            autoRestartPatchCheckbox.CheckedChanged += discordActionsCheckbox_CheckedChanged;
            autoRestartConfigCheckbox.CheckedChanged += discordActionsCheckbox_CheckedChanged;
        }

        private DiscordBranch GetSelectedBranch()
        {
            if (branchesComboBox.SelectedItem is DiscordBranch branch)
                return branch;

            return DiscordBranch.Stable;
        }

        private void RestartDiscord(DiscordBranch branch, string root)
        {
            if (this.CloseDiscord(branch, root))
                this.LaunchDiscord(branch, root);
        }

        private bool CloseDiscord(DiscordBranch branch, string root)
        {
            try
            {
                if (Discord.KillAndWait(branch, rootDirectory: root))
                    return true;

                MessageBox.Show(Resources.ResourceManager.GetString("DiscordCloseTimeout"),
                    Resources.ResourceManager.GetString("DiscordCloseError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"error during Discord shutdown: {ex}");
                MessageBox.Show(string.Format(Resources.ResourceManager.GetString("DiscordCloseDetails"), branch, ex.Message),
                    Resources.ResourceManager.GetString("DiscordCloseError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            return false;
        }

        private void LaunchDiscord(DiscordBranch branch, string root)
        {
            try
            {
                Discord.Launch(branch, root);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"error during Discord launch: {ex.ToString()}");
                MessageBox.Show(ex.Message, Resources.ResourceManager.GetString("DiscordLaunchError"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void resetCfgBtn_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(Resources.ResourceManager.GetString("ResetConfirmation"),
                Resources.ResourceManager.GetString("ResetTitle"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    _cfg.Reset();
                    Application.Restart();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, Resources.ResourceManager.GetString("ConfigurationTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void UpdateTargetControls()
        {
            if (branchesComboBox.SelectedItem is string previousPath)
                branchesComboBox.Items.Remove(previousPath);

            string path = Settings.Default.CustomDiscordRootDirectory;
            bool custom = !string.IsNullOrEmpty(path);
            branchesComboBox.Enabled = !custom;

            var resources = new ComponentResourceManager(typeof(MainForm));
            browseBranchButton.Text = custom
                ? Resources.UseInstalledBranch
                : resources.GetString(nameof(browseBranchButton) + ".Text");

            if (custom)
                branchesComboBox.SelectedIndex = branchesComboBox.Items.Add(path);
            else if (Enum.TryParse(Settings.Default.SelectedDiscordBranch, out DiscordBranch branch) && branchesComboBox.Items.Contains(branch))
                branchesComboBox.SelectedItem = branch;
            else
                branchesComboBox.SelectedIndex = 0;
        }

        private bool TryGetCustomInstallation(out DiscordInstallation installation)
        {
            installation = null;
            if (string.IsNullOrEmpty(Settings.Default.CustomDiscordRootDirectory))
                return true;

            try
            {
                installation = DiscordInstallation.Open(Settings.Default.CustomDiscordRootDirectory);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Resources.ResourceManager.GetString("InvalidDiscordFolder"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        private void browseBranchButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(Settings.Default.CustomDiscordRootDirectory))
                Settings.Default.CustomDiscordRootDirectory = string.Empty;
            else
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = Resources.ResourceManager.GetString("DiscordFolderDescription");
                    dialog.ShowNewFolderButton = false;

                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return;

                    try
                    {
                        var installation = DiscordInstallation.Open(dialog.SelectedPath);
                        Settings.Default.SelectedDiscordBranch = GetSelectedBranch().ToString();
                        Settings.Default.CustomDiscordRootDirectory = installation.RootDirectory;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, Resources.ResourceManager.GetString("InvalidDiscordFolder"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }

            Settings.Default.Save();
            UpdateTargetControls();
        }
    }
}
