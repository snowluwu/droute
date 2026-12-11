using Droute.Core.Discord;
using Droute.Core.Installation;
using System;

namespace Droute.Installer.Classes
{
    internal enum MessageLevel
    {
        Info,
        Stage,
        Ok,
        Success,
        Warning,
        Error
    }

    internal static class PatchActions
    {
        public static bool Install(DiscordBranch branch, Action<MessageLevel, string> log, Action<int> progress = null,
            DiscordInstallation installation = null)
            => Execute(branch, true, log, progress, installation);

        public static bool Uninstall(DiscordBranch branch, Action<MessageLevel, string> log, Action<int> progress = null,
            DiscordInstallation installation = null, string rootDirectory = null)
            => Execute(branch, false, log, progress, installation, rootDirectory);

        private static bool Execute(DiscordBranch branch, bool install,
            Action<MessageLevel, string> log, Action<int> progress, DiscordInstallation installation, string rootDirectory = null)
        {
            string stage = "Preparing installation";
            Action<string> onLog = message => log(MessageLevel.Info, message);
            try
            {
                log(MessageLevel.Info, install
                    ? $"Installing Droute for Discord {branch}..."
                    : $"Removing Droute from Discord {branch}...");
                if (install && installation == null)
                    installation = Discord.GetInstallation(branch);

                if (install)
                    log(MessageLevel.Info, $"Target: {installation.AppDirectory}");
                progress?.Invoke(0);

                Action<int, string> onProgress = (percent, message) =>
                {
                    stage = message;
                    log(MessageLevel.Stage, message);
                    progress?.Invoke(percent);
                };
                Action<string> onStep = message =>
                {
                    stage = message;
                    log(MessageLevel.Info, message);
                };
                Action<string> onSuccess = message => log(MessageLevel.Ok, message);

                if (install)
                {
                    var files = InstallationFiles.FromBytes(Properties.Resources.Droute64, Properties.Resources.WeaveProxy,
                        Properties.Resources.SquirrelHook, Properties.Resources.SquirrelConfig);

                    Action<string> onWarning = warning =>
                    {
                        log(MessageLevel.Warning, warning);
                    };
                    PatchInstaller.Install(installation, files, onProgress, onWarning, onLog, onSuccess, onStep);
                }
                else if (rootDirectory != null)
                {
                    PatchInstaller.UninstallFromRoot(rootDirectory, onProgress, onLog, onStep, onSuccess);
                }
                else if (installation == null)
                {
                    PatchInstaller.Uninstall(branch, onProgress, onLog, onStep, onSuccess);
                }
                else
                {
                    PatchInstaller.Uninstall(installation, onProgress, onLog, onStep, onSuccess);
                }

                progress?.Invoke(100);
                log(MessageLevel.Success, install ? "Installation completed!" : "Removal completed!");
                return true;
            }
            catch (Exception ex)
            {
                log(MessageLevel.Error, $"Failed during {stage.TrimEnd('.')}: {ex.Message}");
                return false;
            }
        }
    }
}
