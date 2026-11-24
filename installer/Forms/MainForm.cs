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
        private readonly ToolTip _targetToolTip;

        public MainForm()
        {
            InitializeComponent();
            components = components ?? new Container();
            _targetToolTip = new ToolTip(components);

            _cfg = new ProxySettings(false);

            try
            {
                _cfg.Load();
                _cfg.Validate();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error on load configuration: \"{ex.Message}\"\nDefault settings will be loaded.", "Error on load configuration",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                _cfg = new ProxySettings(false);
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
                Settings.Default.DiscordBranch = GetSelectedBranch().ToString();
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
                if (Settings.Default.AutoRestartConfig && TryGetCustomInstallation(out var installation))
                {
                    DiscordBranch branch = installation?.Branch ?? GetSelectedBranch();
                    if (Discord.IsRunning(branch, installation?.RootDirectory))
                        this.RestartDiscord(branch, installation?.RootDirectory);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to restart Discord", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            MessageBox.Show("Config has been applied!",
                "Droute: apply changes", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void discordActionsCheckbox_CheckedChanged(object sender, EventArgs e)
        {
            Settings.Default.AutoRestartPatch = autoRestartPatchCheckbox.Checked;
            Settings.Default.AutoRestartConfig = autoRestartConfigCheckbox.Checked;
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
                MessageBox.Show($"Unable to open the logs folder.\n\n{ex.Message}",
                    "Droute: logs", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                MessageBox.Show(ex.Message, "Droute: configuration", MessageBoxButtons.OK, MessageBoxIcon.Error);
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
                    Settings.Default.AutoRestartPatch && Discord.IsRunning(branch, root);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Unable to check Discord processes", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (Settings.Default.AutoRestartPatch && !this.CloseDiscord(branch, root))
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

            autoRestartPatchCheckbox.Checked = Settings.Default.AutoRestartPatch;
            autoRestartConfigCheckbox.Checked = Settings.Default.AutoRestartConfig;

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

                MessageBox.Show("Discord did not exit in time. Close it manually and try again.",
                    "Unable to close Discord", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                Trace.WriteLine($"error during Discord shutdown: {ex}");
                MessageBox.Show($"Unable to close Discord {branch}.\nError: \"{ex.Message}\"",
                    "Unable to close Discord", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                MessageBox.Show(ex.Message, "Unable to launch Discord", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void resetCfgBtn_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show("Droute settings will be deleted from registry. At the same time, patch itself will not be affected.",
                "Are you sure?", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    _cfg.Reset();
                    Application.Restart();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Droute: configuration", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void UpdateTargetControls()
        {
            if (branchesComboBox.SelectedItem is string previousPath)
                branchesComboBox.Items.Remove(previousPath);

            string path = Settings.Default.DiscordPath;
            bool custom = !string.IsNullOrEmpty(path);
            branchesComboBox.Enabled = !custom;

            var resources = new ComponentResourceManager(typeof(MainForm));
            browseBranchButton.Text = resources.GetString(custom ? "UseInstalledBranch" : "browseBranchButton.Text");
            _targetToolTip.SetToolTip(browseBranchButton, custom ? path : null);

            if (custom)
            {
                branchesComboBox.SelectedIndex = branchesComboBox.Items.Add(path);
            }
            else if (Enum.TryParse(Settings.Default.DiscordBranch, out DiscordBranch branch) &&
                branchesComboBox.Items.Contains(branch))
            {
                branchesComboBox.SelectedItem = branch;
            }
            else
            {
                branchesComboBox.SelectedIndex = 0;
            }
        }

        private bool TryGetCustomInstallation(out DiscordInstallation installation)
        {
            installation = null;
            if (string.IsNullOrEmpty(Settings.Default.DiscordPath))
                return true;

            try
            {
                installation = DiscordInstallation.Open(Settings.Default.DiscordPath);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "Invalid Discord folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
        }

        private void browseBranchButton_Click(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(Settings.Default.DiscordPath))
                Settings.Default.DiscordPath = string.Empty;
            else
            {
                using (var dialog = new FolderBrowserDialog())
                {
                    dialog.Description = "Select the Discord root folder containing app-* folders.";
                    dialog.ShowNewFolderButton = false;

                    if (dialog.ShowDialog(this) != DialogResult.OK)
                        return;

                    try
                    {
                        var installation = DiscordInstallation.Open(dialog.SelectedPath);
                        Settings.Default.DiscordBranch = GetSelectedBranch().ToString();
                        Settings.Default.DiscordPath = installation.RootDirectory;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(this, ex.Message, "Invalid Discord folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }

            Settings.Default.Save();
            UpdateTargetControls();
        }
    }
}
