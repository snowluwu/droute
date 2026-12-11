using Droute.Core.Installation;
using System;
using System.IO;
using static Droute.Core.Installation.PatchFiles;

namespace Droute.Core.UpdaterHook
{
    internal static class SquirrelHookInstaller
    {
        private const string UpdaterHookFileName = "Droute.UpdaterHook.dll";
        private const string UpdaterConfigFileName = "Update.exe.config";
        private const string UpdaterFileName = "Update.exe";

        private static string GetUpdaterPath(string rootDirectory)
            => Path.Combine(rootDirectory, UpdaterFileName);

        private static string GetUpdaterHookPath(string rootDirectory)
            => Path.Combine(rootDirectory, UpdaterHookFileName);

        private static string GetUpdaterConfigPath(string rootDirectory)
            => Path.Combine(rootDirectory, UpdaterConfigFileName);

        /// <summary>Installs the Squirrel hook when Update.exe is present.</summary>
        /// <exception cref="IOException">A hook file could not be written.</exception>
        internal static bool InstallIfAvailable(string rootDirectory, byte[] updaterHook, string updaterConfig,
            Action<string> onWarning, Action<string> onLog = null, Action<string> onStep = null)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory) || !Directory.Exists(rootDirectory))
                throw new DirectoryNotFoundException("Root directory not found.");

            if (updaterHook == null || updaterHook.Length == 0)
                throw new ArgumentException("Updater hook is required.", nameof(updaterHook));

            if (string.IsNullOrWhiteSpace(updaterConfig))
                throw new ArgumentException("Updater config is required.", nameof(updaterConfig));

            string updaterPath = GetUpdaterPath(rootDirectory);
            if (!File.Exists(updaterPath))
            {
                Warn(onWarning, "Squirrel hook skipped: Update.exe was not found.");
                return false;
            }

            string hookPath = GetUpdaterHookPath(rootDirectory);
            string configPath = GetUpdaterConfigPath(rootDirectory);
            string suffix = CreateStagingSuffix();
            string stagedHook = hookPath + suffix;
            string stagedConfig = configPath + suffix;

            try
            {
                Log(onStep, "Extracting Droute.UpdaterHook.dll...");
                File.WriteAllBytes(stagedHook, updaterHook);

                Log(onStep, "Extracting Update.exe.config...");
                File.WriteAllText(stagedConfig, updaterConfig);

                PatchFiles.PublishStagedFile(stagedHook, hookPath);
                stagedHook = null;

                PatchFiles.PublishStagedFile(stagedConfig, configPath);
                stagedConfig = null;
            }
            finally
            {
                Cleanup(stagedHook, onWarning);
                Cleanup(stagedConfig, onWarning);
            }

            return true;
        }

        /// <summary>
        /// Removes the Squirrel hook and config, ignoring missing files.
        /// </summary>
        internal static bool Uninstall(string rootDirectory, Action<string> onStep = null)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Root directory is required.", nameof(rootDirectory));

            if (!Directory.Exists(rootDirectory))
                return false;

            string hookPath = GetUpdaterHookPath(rootDirectory);
            string configPath = GetUpdaterConfigPath(rootDirectory);

            bool removedHook = RemoveFile(hookPath, onStep);
            bool removedConfig = RemoveFile(configPath, onStep);
            return removedHook || removedConfig;
        }
    }
}
