using Droute.Core.Discord;
using Droute.Core.Installation;
using System;

namespace Droute.Installer.Classes
{
    internal enum MessageLevel
    {
        Info,
        Stage,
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
            try
            {
                string target = rootDirectory ?? installation?.RootDirectory ?? branch.ToString();
                log(MessageLevel.Info, install
                    ? $"Installing Droute for Discord {target}."
                    : $"Removing Droute from Discord {target}.");
                progress?.Invoke(0);

                Action<int, string> onProgress = (percent, message) =>
                {
                    log(MessageLevel.Stage, message);
                    progress?.Invoke(percent);
                };

                if (install)
                {
                    var files = InstallationFiles.FromBytes(Properties.Resources.Droute64, Properties.Resources.WeaveProxy,
                        Properties.Resources.SquirrelHook, Properties.Resources.SquirrelConfig);

                    Action<string> onWarning = warning => log(MessageLevel.Warning, warning);
                    if (installation == null)
                        PatchInstaller.Install(branch, files, onProgress, onWarning);
                    else
                        PatchInstaller.Install(installation, files, onProgress, onWarning);
                }
                else if (rootDirectory != null)
                {
                    PatchInstaller.UninstallFromRoot(rootDirectory, onProgress);
                }
                else if (installation == null)
                {
                    PatchInstaller.Uninstall(branch, onProgress);
                }
                else
                {
                    PatchInstaller.Uninstall(installation, onProgress);
                }

                progress?.Invoke(100);
                log(MessageLevel.Success, install
                    ? $"Droute installed for Discord {target}."
                    : $"Droute removed from Discord {target}.");
                return true;
            }
            catch (Exception ex)
            {
                log(MessageLevel.Error, ex.Message);
                return false;
            }
        }
    }
}
