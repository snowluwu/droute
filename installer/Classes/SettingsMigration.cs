using Droute.Installer.Properties;
using Microsoft.Win32;
using System;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Xml.Linq;


namespace Droute.Installer.Classes
{
    internal static class Migration
    {
        internal static void MigrateRegistry()
        {
            using (var root = Registry.CurrentUser.OpenSubKey(Core.Settings.RegistryPath, writable: true))
            {
                if (root == null)
                    return;

                using (var proxy = root.CreateSubKey("proxy"))
                {
                    foreach (string name in new[]
                    {
                        nameof(Core.Settings.Host),
                        nameof(Core.Settings.Port),
                        nameof(Core.Settings.User),
                        nameof(Core.Settings.Password),
                        nameof(Core.Settings.ConnectTimeout),
                        nameof(Core.Settings.ReconnectInterval),
                    })
                    {
                        object value = root.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);

                        if (value == null)
                            continue;

                        if (proxy.GetValue(name) == null)
                            proxy.SetValue(name, value, root.GetValueKind(name));

                        root.DeleteValue(name, throwOnMissingValue: false);
                    }
                }
            }
        }

        private const string LegacyVersion = "2.3.1.0";
        private const string LegacyMigrationMarker = "InstallerSettingsMigratedFrom231";

        internal static void MigrateInstaller()
        {
            using (var existing = Registry.CurrentUser.OpenSubKey(Core.Settings.RegistryPath))
            {
                if (existing?.GetValue(LegacyMigrationMarker) is int migrated && migrated == 1)
                    return;
            }

            string currentPath = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
            string legacyPath = FindLegacySettings(currentPath);
            var legacy = ReadSettingsSection(legacyPath);
            if (legacy == null)
                return;

            var current = ReadSettingsSection(currentPath);
            ImportPreference(legacy, current, nameof(Settings.ManageDiscordDuringPatch));
            ImportPreference(legacy, current, nameof(Settings.RestartDiscordOnProxyChange));
            ImportPreference(legacy, current, nameof(Settings.InterfaceLanguage));
            Settings.Default.Save();

            string directory = ReadSetting(legacy, "CustomDiscordRootDirectory");
            string branch = ReadSetting(legacy, "SelectedDiscordBranch");
            MigrateLaunchTarget(directory, branch);

            using (var root = Registry.CurrentUser.CreateSubKey(Core.Settings.RegistryPath))
                root.SetValue(LegacyMigrationMarker, 1, RegistryValueKind.DWord);
        }

        private static string FindLegacySettings(string currentPath)
        {
            string identityDirectory = Path.GetDirectoryName(Path.GetDirectoryName(currentPath));
            string sibling = Path.Combine(identityDirectory, LegacyVersion, "user.config");
            if (File.Exists(sibling))
                return sibling;

            // .NET Framework gives each installer location its own configuration directory.
            string companyDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "snowluwu");
            if (!Directory.Exists(companyDirectory))
                return null;

            return Directory.EnumerateDirectories(companyDirectory)
                .Select(directory => Path.Combine(directory, LegacyVersion, "user.config"))
                .Where(File.Exists)
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .FirstOrDefault(path => ReadSettingsSection(path) != null);
        }

        private static XElement ReadSettingsSection(string path)
        {
            if (!File.Exists(path))
                return null;

            return XDocument.Load(path).Root?.Element("userSettings")?.Element(typeof(Settings).FullName);
        }

        private static string ReadSetting(XElement section, string name)
            => section?.Elements("setting")
                .FirstOrDefault(entry => (string)entry.Attribute("name") == name)?.Element("value")?.Value;

        private static void ImportPreference(XElement legacy, XElement current, string name)
        {
            if (ReadSetting(current, name) != null)
                return;

            string value = ReadSetting(legacy, name);
            if (Settings.Default.Properties[name].PropertyType == typeof(bool))
            {
                if (bool.TryParse(value, out bool enabled))
                    Settings.Default[name] = enabled;
            }
            else if (value == "en" || value == "ru" || value == "zh-Hans")
            {
                Settings.Default[name] = value;
            }
        }

        private static void MigrateLaunchTarget(string directory, string selectedBranch)
        {
            // PTB is now available through a custom path if a compatible Phoenix build is installed.
            if (string.IsNullOrWhiteSpace(directory) && selectedBranch == "PTB")
            {
                string ptb = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DiscordPTB");
                if (Directory.Exists(ptb))
                    directory = ptb;
            }

            using (var launcher = Registry.CurrentUser.CreateSubKey(Core.Settings.RegistryPath + @"\launcher"))
            {
                const string targetName = nameof(Core.Settings.LaunchTarget);
                const string branchName = nameof(Core.Settings.DiscordBranch);
                const string directoryName = nameof(Core.Settings.CustomDiscordDirectory);
                if (launcher.GetValue(targetName) != null)
                    return;

                bool custom = !string.IsNullOrWhiteSpace(directory);
                if (custom && launcher.GetValue(directoryName) == null)
                    launcher.SetValue(directoryName, directory);

                var branch = selectedBranch == "Canary" ? Core.DiscordBranch.Canary : Core.DiscordBranch.Stable;
                if (launcher.GetValue(branchName) == null)
                    launcher.SetValue(branchName, (int)branch);

                launcher.SetValue(targetName, (int)(custom ? Core.LaunchTarget.Custom : Core.LaunchTarget.Standard));
            }
        }
    }
}
