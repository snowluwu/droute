using Droute.Core;
using Droute.Installer.Classes;
using Droute.Ui;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Resources = Droute.Installer.Properties.Resources;

namespace Droute.Installer.Forms
{
    public partial class MainForm : Form
    {
        #region [ Interop ]

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

        #endregion

        private Settings settings;
        private string readyText;
        private bool restoringTarget;
        private bool proxyError;

        private enum Status
        {
            None,
            Success,
            Warning,
            Error
        }

        /// <summary>
        /// Keeps the status bar concise and shows optional details in a dialog.
        /// </summary>
        private void SetStatus(Status status, string message, string details = null)
        {
            Color color;
            switch (status)
            {
                case Status.Success:
                    color = Color.FromArgb(129, 201, 149);
                    break;
                case Status.Warning:
                    color = Color.FromArgb(250, 196, 89);
                    break;
                case Status.Error:
                    color = Color.FromArgb(255, 138, 139);
                    break;
                default:
                    color = Color.FromArgb(196, 200, 209);
                    break;
            }

            proxyError = false;
            statusDot.ForeColor = color;
            statusLabel.ForeColor = color;
            statusLabel.Text = message;
            if (string.IsNullOrWhiteSpace(details))
                return;

            var icon = status == Status.Error ? MessageBoxIcon.Error : MessageBoxIcon.Warning;
            MessageBox.Show(this, details, message, MessageBoxButtons.OK, icon);
        }

        public MainForm()
        {
            InitializeComponent();
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            readyText = statusLabel.Text;
            SetStatus(Status.None, readyText);

            UpdateInstallationStatus();
            LoadInstallationPreferences();

            var assembly = typeof(MainForm).Assembly.GetName();
            aboutVersion.Text = string.Format(Resources.AboutVersion, assembly.Version.ToString(3), Application.CompanyName);

            LoadDiscordSettings(Settings.Load());
            LoadProxySettings();
        }

        private void UpdateInstallationStatus()
        {
            bool installed = Installation.IsInstalled;
            uninstallButton.Enabled = Installation.HasInstalledFiles;
            drouteStatus.Text = installed ? Resources.Installed : Resources.NotInstalled;
        }

        private void LoadInstallationPreferences()
        {
            var preferences = Properties.Settings.Default;
            createShortcuts.Checked = !preferences.ReplaceDiscordShortcuts;
            replaceDiscordShortcuts.Checked = preferences.ReplaceDiscordShortcuts;
            launchDrunOnStartup.Checked = preferences.LaunchDrunOnStartup;
            restartDiscordBeforeChanges.Checked = preferences.ManageDiscordDuringPatch;
        }

        private void restartDiscordBeforeChanges_CheckedChanged(object sender, EventArgs e)
            => SavePreference(restartDiscordBeforeChanges.Checked, nameof(Properties.Settings.ManageDiscordDuringPatch));

        private void replaceDiscordShortcuts_CheckedChanged(object sender, EventArgs e)
            => SavePreference(replaceDiscordShortcuts.Checked, nameof(Properties.Settings.ReplaceDiscordShortcuts));

        private void launchDrunOnStartup_CheckedChanged(object sender, EventArgs e)
            => SavePreference(launchDrunOnStartup.Checked, nameof(Properties.Settings.LaunchDrunOnStartup));

        /// <summary>
        /// Saves only the changed preference and restores its previous value if saving fails.
        /// </summary>
        private void SavePreference(bool value, string name)
        {
            var preferences = Properties.Settings.Default;
            bool previous = (bool)preferences[name];

            if (previous == value)
                return;

            preferences[name] = value;

            try { preferences.Save(); }
            catch (Exception ex) when (ex is System.Configuration.ConfigurationErrorsException ||
                ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                preferences[name] = previous;
                LoadInstallationPreferences();
                SetStatus(Status.Error, name == nameof(Properties.Settings.ManageDiscordDuringPatch)
                    ? Resources.InstallationPreferenceSaveError : Resources.IntegrationSaveError, ex.Message);
            }
        }

        private void installButton_Click(object sender, EventArgs e)
        {
            UpdateSunbirdAvailability();
            var discord = ResolveDiscord(settings);
            if (discord == null)
            {
                UpdateLaunchTarget();
                sidebar.SelectedTab = discordTab;
                SetStatus(Status.Warning, Resources.ChooseInstallation);
                return;
            }
            RunInstallation(true, discord);
        }

        private void uninstallButton_Click(object sender, EventArgs e)
            => RunInstallation(false);

        /// <summary>
        /// Reports one result per operation. A completion message must not hide a warning.
        /// </summary>
        private void RunInstallation(bool install, Discord discord = null)
        {
            bool restartDiscord = false;
            if (Properties.Settings.Default.ManageDiscordDuringPatch)
            {
                discord = discord ?? ResolveDiscord(settings);
                if (discord != null)
                {
                    try
                    {
                        restartDiscord = install && discord.IsRunning();
                        if (!discord.Close())
                            throw new TimeoutException(Resources.DiscordCloseTimeout);
                    }
                    catch (Exception ex)
                    {
                        LogInstallation(InstallationLogLevel.Warn, $"Could not close Discord ({ex.GetType().Name}, 0x{ex.HResult:X8}).");
                        SetStatus(Status.Warning, Resources.DiscordCloseError, ex.Message);
                        return;
                    }
                }
            }

            try
            {
                string warning = null;
                if (install)
                    warning = InstallationService.Install(settings, IntegrationOptions.FromPreferences(), discord, LogInstallation);
                else
                    InstallationService.Uninstall(LogInstallation);

                if (restartDiscord)
                {
                    try { LaunchDiscord(); }
                    catch (Exception ex)
                    {
                        LogInstallation(InstallationLogLevel.Warn, $"Could not restart Discord ({ex.GetType().Name}, 0x{ex.HResult:X8}).");
                        string details = warning == null ? ex.Message :
                            ex.Message + Environment.NewLine + string.Format(Resources.ShortcutWarning, warning);
                        SetStatus(Status.Warning, Resources.RestartFailed, details);
                        return;
                    }
                }

                if (warning != null)
                    SetStatus(Status.Warning, Resources.ShortcutsSkipped, string.Format(Resources.ShortcutWarning, warning));
                else
                {
                    LogInstallation(InstallationLogLevel.Ok, install ? "Installation completed!" : "Removal completed!");
                    SetStatus(Status.Success, install ? Resources.InstallComplete : Resources.RemovalComplete);
                }
            }
            catch (Exception ex)
            {
                string message = install ? "Installation failed" : "Removal failed";
                LogInstallation(InstallationLogLevel.Error, $"{message} ({ex.GetType().Name}, 0x{ex.HResult:X8}).");
                SetStatus(Status.Error, install ? Resources.InstallFailed : Resources.RemovalFailed, ex.Message);
            }
            finally { UpdateInstallationStatus(); }
        }

        private static void LogInstallation(InstallationLogLevel level, string message)
        {
            string label = level.ToString().ToUpperInvariant();
            string indent = level == InstallationLogLevel.Step ? "  " : string.Empty;
            Debug.WriteLine($"[ {label} ] {indent}{message}");
        }

        /// <summary>
        /// Keeps a valid custom installation, then prefers Stable followed by Canary.
        /// </summary>
        private void LoadDiscordSettings(Settings saved)
        {
            fixElectronFallback.Checked = saved.FixElectronFallback;
            discordBranches.Items.Clear();
            foreach (DiscordBranch branch in Enum.GetValues(typeof(DiscordBranch)))
            {
                if (ResolveDiscord(new Settings { DiscordBranch = branch }) != null)
                    discordBranches.Items.Add(branch);
            }

            bool standard = discordBranches.Items.Count > 0;
            standardTarget.Enabled = standard;
            if (standard)
                discordBranches.SelectedIndex = Math.Max(0, discordBranches.Items.IndexOf(saved.DiscordBranch));

            bool custom = saved.LaunchTarget == LaunchTarget.Custom && ResolveDiscord(saved) != null;
            if (custom || !standard)
                customTarget.Checked = true;
            else
                standardTarget.Checked = true;

            // CheckedChanged can fire while the initial selection is being restored.
            settings = saved;
            UpdateSunbirdAvailability();
            UpdateLaunchTarget();
        }

        protected override void OnActivated(EventArgs e)
        {
            base.OnActivated(e);
            if (settings != null)
                UpdateSunbirdAvailability();
        }

        private void UpdateSunbirdAvailability()
        {
            bool available = File.Exists(Installation.SunbirdPath);
            includeSunbird.Enabled = available;
            includeSunbird.Checked = available && settings.UseSunbird;

            if (!available && settings.UseSunbird)
                SaveSunbirdPreference(false);
        }

        private void standardTarget_CheckedChanged(object sender, EventArgs e)
        {
            if (settings != null && standardTarget.Checked)
                UpdateLaunchTarget();
        }

        private void customTarget_CheckedChanged(object sender, EventArgs e)
        {
            if (settings != null && customTarget.Checked)
                UpdateLaunchTarget();
        }

        private void fixElectronFallback_CheckedChanged(object sender, EventArgs e)
        {
            if (settings == null || fixElectronFallback.Checked == settings.FixElectronFallback)
                return;

            try { settings.SaveFixElectronFallback(fixElectronFallback.Checked); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                fixElectronFallback.Checked = settings.FixElectronFallback;
                SetStatus(Status.Error, Resources.TargetSaveError, ex.Message);
            }
        }

        /// <summary>
        /// Applies the Sunbird preference to the next launch for any target.
        /// </summary>
        private void includeSunbird_CheckedChanged(object sender, EventArgs e)
        {
            if (settings == null || !includeSunbird.Enabled || includeSunbird.Checked == settings.UseSunbird)
                return;

            if (includeSunbird.Checked && !File.Exists(Installation.SunbirdPath))
            {
                UpdateSunbirdAvailability();
                return;
            }

            SaveSunbirdPreference(includeSunbird.Checked);
        }

        private void SaveSunbirdPreference(bool enabled)
        {
            try { settings.SaveSunbird(enabled); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException)
            {
                includeSunbird.Checked = includeSunbird.Enabled && settings.UseSunbird;
                SetStatus(Status.Error, Resources.SunbirdSaveError, ex.Message);
            }
        }

        /// <summary>
        /// Applies a release channel selected by the user.
        /// </summary>
        private void discordBranches_SelectionChangeCommitted(object sender, EventArgs e)
            => UpdateLaunchTarget();

        /// <summary>
        /// Checks the selected Discord root before replacing the saved custom path.
        /// </summary>
        private void chooseDirectoryButton_Click(object sender, EventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                dialog.Description = Resources.DiscordFolderDescription;
                dialog.ShowNewFolderButton = false;

                if (Directory.Exists(settings.CustomDiscordDirectory))
                    dialog.SelectedPath = settings.CustomDiscordDirectory;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                    return;

                var candidate = new Settings
                {
                    LaunchTarget = LaunchTarget.Custom,
                    CustomDiscordDirectory = dialog.SelectedPath
                };

                var discord = ResolveDiscord(candidate);
                if (discord == null)
                {
                    SetStatus(Status.Warning, Resources.DiscordNotFoundTitle, Resources.DiscordNotFoundMessage);
                    return;
                }

                UpdateLaunchTarget(discord.RootDirectory);
            }
        }

        /// <summary>
        /// Updates the available controls and saves changes only for a valid installation.
        /// </summary>
        private void UpdateLaunchTarget(string directory = null)
        {
            if (restoringTarget)
                return;

            var candidate = new Settings
            {
                LaunchTarget = customTarget.Checked ? LaunchTarget.Custom : LaunchTarget.Standard,
                DiscordBranch = standardTarget.Checked && discordBranches.SelectedItem is DiscordBranch branch
                    ? branch : settings.DiscordBranch,
                CustomDiscordDirectory = directory ?? settings.CustomDiscordDirectory
            };

            var discord = ResolveDiscord(candidate);
            UpdateDiscordControls(candidate, discord);
            if (discord == null)
                return;

            if (candidate.LaunchTarget == settings.LaunchTarget &&
                candidate.DiscordBranch == settings.DiscordBranch &&
                candidate.CustomDiscordDirectory == settings.CustomDiscordDirectory)
                return;

            try
            {
                candidate.SaveLaunchTarget();
                settings.LaunchTarget = candidate.LaunchTarget;
                settings.DiscordBranch = candidate.DiscordBranch;
                settings.CustomDiscordDirectory = candidate.CustomDiscordDirectory;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Security.SecurityException || ex is ArgumentException)
            {
                restoringTarget = true;

                try
                {
                    if (settings.LaunchTarget == LaunchTarget.Custom || !standardTarget.Enabled)
                        customTarget.Checked = true;
                    else
                    {
                        standardTarget.Checked = true;
                        discordBranches.SelectedIndex = discordBranches.Items.IndexOf(settings.DiscordBranch);
                    }
                    UpdateDiscordControls(settings, ResolveDiscord(settings));
                }
                finally { restoringTarget = false; }

                SetStatus(Status.Error, Resources.TargetSaveError, ex.Message);
            }
        }

        private void UpdateDiscordControls(Settings target, Discord discord)
        {
            bool custom = customTarget.Checked;

            discordBranches.Enabled = standardTarget.Checked;

            customDiscordPath.Enabled = chooseDirectoryButton.Enabled = custom;
            customDiscordPath.Text = custom ? target.CustomDiscordDirectory : discord?.RootDirectory ?? string.Empty;
            customDiscordPath.PlaceholderText = custom ? Resources.DiscordFolderDescription : string.Empty;

            installButton.Enabled = discord != null;
        }

        /// <summary>
        /// Returns the selected installation or null if its directory is unavailable or invalid.
        /// </summary>
        private static Discord ResolveDiscord(Settings candidate)
        {
            try { return Discord.Resolve(candidate); }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException ||
                ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
            {
                return null;
            }
        }

        /// <summary>
        /// Loads the saved proxy server and restart preference.
        /// </summary>
        private void LoadProxySettings()
        {
            proxyAddress.Text = settings.Host;
            proxyPort.Value = Math.Max(proxyPort.Minimum, Math.Min(proxyPort.Maximum, settings.Port));
            proxyUser.Text = settings.User;
            proxyPassword.Text = settings.Password;
            proxyAuthentication.Checked = settings.User.Length > 0 && settings.Password.Length > 0;
            restartDiscordOnProxyChange.Checked = Properties.Settings.Default.RestartDiscordOnProxyChange;
            UpdateProxyAuthentication();
        }

        /// <summary>
        /// Keeps credentials available while authentication is toggled before applying changes.
        /// </summary>
        private void proxyAuthentication_CheckedChanged(object sender, EventArgs e)
            => UpdateProxyAuthentication();

        /// <summary>
        /// Enables both credential fields only when authentication is selected.
        /// </summary>
        private void UpdateProxyAuthentication()
        {
            proxyUser.Enabled = proxyPassword.Enabled = proxyAuthentication.Checked;
        }

        /// <summary>
        /// Saves valid input and restarts the running client only when its proxy changed.
        /// </summary>
        private async void applyProxySettings_Click(object sender, EventArgs e)
        {
            var proxy = new Settings
            {
                Host = proxyAddress.Text.Trim(),
                Port = (int)proxyPort.Value,
                User = proxyAuthentication.Checked ? proxyUser.Text : string.Empty,
                Password = proxyAuthentication.Checked ? proxyPassword.Text : string.Empty
            };

            if (!ValidateProxy(proxy))
                return;

            bool restart = restartDiscordOnProxyChange.Checked;
            bool changed;

            try
            {
                changed = SaveProxySettings(proxy, restart);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException || ex is ArgumentException ||
                ex is System.Configuration.ConfigurationErrorsException || ex is InvalidDataException)
            {
                SetStatus(Status.Error, Resources.ProxySaveError, ex.Message);
                proxyError = true;
                return;
            }

            proxyAddress.Text = proxy.Host;
            proxyUser.Text = proxy.User;
            proxyPassword.Text = proxy.Password;

            if (proxyError)
                SetStatus(Status.None, readyText);

            if (changed && restart && Installation.IsInstalled)
                await RestartDiscordAsync();
        }

        /// <summary>
        /// Checks the server address and the SOCKS5 credential length limits in bytes.
        /// </summary>
        private bool ValidateProxy(Settings proxy)
        {
            if (Uri.CheckHostName(proxy.Host) == UriHostNameType.Unknown)
                return ShowProxyError(proxyAddress, Resources.InvalidProxyHost);

            if (!proxyAuthentication.Checked)
                return true;

            if (string.IsNullOrWhiteSpace(proxy.User) || Encoding.Default.GetByteCount(proxy.User) > 255)
                return ShowProxyError(proxyUser, Resources.InvalidProxyUser);

            if (proxy.Password.Length == 0 || Encoding.Default.GetByteCount(proxy.Password) > 255)
                return ShowProxyError(proxyPassword, Resources.InvalidProxyPassword);

            return true;
        }

        /// <summary>
        /// Focuses the field that needs correction and reports validation failure.
        /// </summary>
        private bool ShowProxyError(DrTextBox field, string message)
        {
            SetStatus(Status.Warning, Resources.CheckProxy, message);
            proxyError = true;

            field.Select();
            field.SelectAll();

            return false;
        }

        /// <summary>
        /// Saves the restart preference separately and returns whether the proxy server changed.
        /// </summary>
        private bool SaveProxySettings(Settings proxy, bool restart)
        {
            var preferences = Properties.Settings.Default;
            if (preferences.RestartDiscordOnProxyChange != restart)
            {
                preferences.RestartDiscordOnProxyChange = restart;
                preferences.Save();
            }

            if (settings.Host == proxy.Host && settings.Port == proxy.Port &&
                settings.User == proxy.User && settings.Password == proxy.Password)
                return false;

            proxy.SaveProxy();
            settings.Host = proxy.Host;
            settings.Port = proxy.Port;
            settings.User = proxy.User;
            settings.Password = proxy.Password;
            return true;
        }

        /// <summary>
        /// Keeps the UI responsive while Discord exits and the launcher starts.
        /// </summary>
        private async Task RestartDiscordAsync()
        {
            var discord = ResolveDiscord(settings);
            if (discord == null)
                return;

            applyProxySettings.Enabled = false;
            sidebar.Enabled = false;

            try { await Task.Run(() => RestartDiscord(discord)); }
            catch (Exception ex)
            {
                SetStatus(Status.Warning, Resources.RestartFailed, Resources.ProxyRestartError + Environment.NewLine + ex.Message);
            }
            finally
            {
                sidebar.Enabled = true;
                applyProxySettings.Enabled = true;
            }
        }

        /// <summary>
        /// Restarts only the selected running client through the installed Droute launcher.
        /// </summary>
        private static void RestartDiscord(Discord discord)
        {
            if (!discord.IsRunning())
                return;

            if (!discord.Close())
                throw new TimeoutException(Resources.DiscordCloseTimeout);

            LaunchDiscord();
        }

        private static void LaunchDiscord()
        {
            using (Process.Start(new ProcessStartInfo(Installation.LauncherPath)
            {
                WorkingDirectory = Installation.DirectoryPath,
                UseShellExecute = false
            })) { }
        }

        private void migrationLink_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
            => OpenWebPage("https://github.com/snowluwu/droute/blob/phoenix/MIGRATION.md");

        private void projectButton_Click(object sender, EventArgs e)
            => OpenWebPage("https://github.com/snowluwu/droute");

        private void releasesButton_Click(object sender, EventArgs e)
            => OpenWebPage("https://github.com/snowluwu/droute/releases");

        private void licenseButton_Click(object sender, EventArgs e)
            => OpenWebPage("https://github.com/snowluwu/droute/blob/HEAD/LICENSE");

        /// <summary>
        /// Opens an About link in the default browser.
        /// </summary>
        private void OpenWebPage(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) when (ex is Win32Exception || ex is InvalidOperationException) { SetStatus(Status.Warning, Resources.LinkOpenError, url + Environment.NewLine + ex.Message); }
        }

        /// <summary>
        /// Applies the title bar theme when Windows creates the form handle.
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (!DesignMode && LicenseManager.UsageMode != LicenseUsageMode.Designtime)
                SetDarkTitleBar(Handle);
        }

        /// <summary>
        /// Uses the dark title bar attributes supported by the current Windows version.
        /// </summary>
        private static void SetDarkTitleBar(IntPtr hwnd)
        {
            int color = ColorTranslator.ToWin32(DrPalette.ColorOf(DrPalette.Window));
            int dark = 1;

            // windows 11
            if (DwmSetWindowAttribute(hwnd, 35, ref color, sizeof(int)) == 0)
            {
                int textColor = ColorTranslator.ToWin32(DrPalette.ColorOf(DrPalette.Text));
                DwmSetWindowAttribute(hwnd, 36, ref textColor, sizeof(int));
                return;
            }

            // windows 10
            if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
        }
    }
}
