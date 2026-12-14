using Droute.Core;
using System;
using System.IO;

namespace Droute.Installer.Classes
{
    internal static class InstallationService
    {
        public static string Install(Settings settings, IntegrationOptions options, Discord discord = null, Action<InstallationLogLevel, string> log = null)
        {
            string shortcutWarning = null;
            bool needsShortcuts = options.CreateDesktopShortcut || options.CreateStartMenuShortcut;
            bool needsDiscord = needsShortcuts || options.ReplaceDiscordShortcuts;

            if (discord == null && (needsDiscord || options.LaunchDrunOnStartup || settings.LaunchTarget == LaunchTarget.Custom))
            {
                try { discord = Discord.Resolve(settings); }
                catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is NotSupportedException)
                {
                    if (options.LaunchDrunOnStartup)
                        throw;

                    if (needsDiscord) shortcutWarning = ex.Message;
                }
            }

            string branch = settings.LaunchTarget == LaunchTarget.Custom
                ? discord?.Branch?.ToString() ?? "Custom" : settings.DiscordBranch.ToString();

            log?.Invoke(InstallationLogLevel.Stage, $"Installing Droute for Discord {branch}...");
            log?.Invoke(InstallationLogLevel.Info, $"Target: {Installation.DirectoryPath}");
            bool sunbirdAvailable = File.Exists(Installation.SunbirdPath);
            log?.Invoke(InstallationLogLevel.Info, $"Sunbird Support: {(settings.UseSunbird && sunbirdAvailable ? "Enabled" : "Disabled")}");
            if (settings.UseSunbird && !sunbirdAvailable)
                log?.Invoke(InstallationLogLevel.Warn, "Sunbird was requested, but phoenix.dll was not found.");
            log?.Invoke(InstallationLogLevel.Step, "Checking installation...");

            void LogStep(string message) => log?.Invoke(InstallationLogLevel.Step, message);
            void LogWarning(string message) => log?.Invoke(InstallationLogLevel.Warn, message);

            InstallFiles(LogStep, LogWarning);

            if (needsShortcuts)
            {
                log?.Invoke(InstallationLogLevel.Stage, "Setting up shortcuts...");

                if (shortcutWarning == null)
                    DrouteShortcuts.Apply(discord, options.CreateDesktopShortcut, options.CreateStartMenuShortcut, LogStep);
                else
                    LogWarning($"Skipping shortcuts: {shortcutWarning}");
            }

            if (options.ReplaceDiscordShortcuts)
            {
                log?.Invoke(InstallationLogLevel.Stage, "Replacing Discord shortcuts...");

                if (shortcutWarning == null)
                    DrouteIntegration.ReplaceDiscordShortcuts(discord, LogStep);
                else
                    LogWarning($"Skipping Discord shortcut replacement: {shortcutWarning}");
            }
            else
                DrouteIntegration.RestoreDiscordShortcuts(LogStep);

            if (options.LaunchDrunOnStartup)
            {
                log?.Invoke(InstallationLogLevel.Stage, "Configuring startup...");
                DrouteIntegration.EnableStartup(discord, LogStep);
            }
            else
                DrouteIntegration.DisableStartup(LogStep);

            return shortcutWarning;
        }

        private static void InstallFiles(Action<string> info, Action<string> warn)
        {
            using (var stream = typeof(InstallationService).Assembly.GetManifestResourceStream("drun.exe"))
            using (var reader = new BinaryReader(stream))
            {
                byte[] launcher = reader.ReadBytes(checked((int)stream.Length));
                Installation.Install(Properties.Resources.Droute64, Properties.Resources.WeaveProxy, launcher, info, warn);
            }
        }

        public static void Uninstall(Action<InstallationLogLevel, string> log = null)
        {
            log?.Invoke(InstallationLogLevel.Stage, "Removing Droute from Discord...");
            log?.Invoke(InstallationLogLevel.Info, $"Target: {Installation.DirectoryPath}");
            void LogStep(string message) => log?.Invoke(InstallationLogLevel.Step, message);

            DrouteIntegration.RestoreAll(LogStep);
            DrouteShortcuts.Remove(LogStep);
            Installation.Uninstall(LogStep);
        }
    }
}
