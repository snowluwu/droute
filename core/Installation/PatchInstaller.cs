using System;
using System.Collections.Generic;
using System.IO;
using Droute.Core.Discord;
using DiscordClient = Droute.Core.Discord.Discord;
using static Droute.Core.Installation.PatchFiles;
using Droute.Core.UpdaterHook;

namespace Droute.Core.Installation
{
    /// <summary>
    /// Installs and removes the native patch and updater hook independently or together.
    /// </summary>
    public static class PatchInstaller
    {
        public const string ProxyFileName = "version.dll";
        public const string NativeLibraryFileName = "droute.dll";
        public const string WeaveLibraryFileName = "weave_proxy.dll";

        public static string GetProxyPath(string appDirectory)
            => Path.Combine(appDirectory, ProxyFileName);

        public static string GetNativeLibraryPath(string appDirectory)
            => Path.Combine(appDirectory, NativeLibraryFileName);

        public static string GetWeaveLibraryPath(string appDirectory)
            => Path.Combine(appDirectory, WeaveLibraryFileName);

        /// <summary>
        /// Checks for all three patch files; does not verify their contents or runtime state
        /// </summary>
        public static bool HasPatchFiles(string appDirectory)
            => !string.IsNullOrEmpty(appDirectory) &&
                File.Exists(GetProxyPath(appDirectory)) && File.Exists(GetNativeLibraryPath(appDirectory)) &&
                File.Exists(GetWeaveLibraryPath(appDirectory));

        /// <summary>
        /// Installs the patch and, when available, the Squirrel hook for the latest app version.
        /// </summary>
        public static void Install(DiscordBranch branch, InstallationFiles files,
            Action<int, string> onProgress = null, Action<string> onWarning = null, Action<string> onLog = null,
            Action<string> onSuccess = null, Action<string> onStep = null)
            => Install(DiscordClient.GetInstallation(branch), files, onProgress, onWarning, onLog, onSuccess, onStep);

        /// <summary>Installs the patch and the Squirrel hook when available. Close Discord first.</summary>
        /// <exception cref="IOException">A target file could not be written; earlier steps may have completed.</exception>
        public static void Install(DiscordInstallation installation, InstallationFiles files,
            Action<int, string> onProgress = null, Action<string> onWarning = null, Action<string> onLog = null,
            Action<string> onSuccess = null, Action<string> onStep = null)
        {
            if (installation == null)
                throw new ArgumentNullException(nameof(installation));

            if (files == null)
                throw new ArgumentNullException(nameof(files));

            Report(onProgress, 10, "Checking installation...");

            Report(onProgress, 15, "Installing Discord patch...");
            InstallPatch(installation.AppDirectory, files.NativeLibrary, files.WeaveLibrary, onWarning, onLog,
                onStep);
            Log(onSuccess, "Discord patch installed!");

            Report(onProgress, 85, "Installing Squirrel Hook...");
            if (SquirrelHookInstaller.InstallIfAvailable(installation.RootDirectory, files.SquirrelHook,
                files.SquirrelConfig, onWarning, onLog, onStep))
                Log(onSuccess, "Squirrel Hook installed!");
        }

        /// <summary>Installs only the native patch in an existing app directory; close discord first.</summary>
        /// <exception cref="DirectoryNotFoundException">The app directory does not exist.</exception>
        /// <exception cref="IOException">A patch file could not be prepared or published.</exception>
        public static void InstallPatch(string appDirectory, byte[] nativeLibrary, byte[] weaveLibrary,
            Action<string> onWarning = null, Action<string> onLog = null, Action<string> onStep = null)
        {
            if (string.IsNullOrWhiteSpace(appDirectory) || !Directory.Exists(appDirectory))
                throw new DirectoryNotFoundException("App directory not found.");

            if (nativeLibrary == null || nativeLibrary.Length == 0)
                throw new ArgumentException("Native library is required.", nameof(nativeLibrary));

            if (weaveLibrary == null || weaveLibrary.Length == 0)
                throw new ArgumentException("Weave library is required.", nameof(weaveLibrary));

            string suffix = CreateStagingSuffix();
            string weavePath = GetWeaveLibraryPath(appDirectory);
            string nativePath = GetNativeLibraryPath(appDirectory);
            string proxyPath = GetProxyPath(appDirectory);
            string stagedWeave = weavePath + suffix;
            string stagedNative = nativePath + suffix;
            string stagedProxy = proxyPath + suffix;

            var files = new[]
            {
                new { Target = weavePath, Staged = stagedWeave },
                new { Target = nativePath, Staged = stagedNative },
                new { Target = proxyPath, Staged = stagedProxy }
            };

            bool[] existed = Array.ConvertAll(files, file => File.Exists(file.Target));
            int publishedCount = 0;
            bool[] keepBackup = new bool[files.Length];

            try
            {
                Log(onStep, "Extracting droute.dll...");
                File.WriteAllBytes(stagedNative, nativeLibrary);
                Log(onStep, "Extracting weave_proxy.dll...");
                File.WriteAllBytes(stagedWeave, weaveLibrary);
                Log(onStep, "Copying version.dll from the system directory...");
                PatchFiles.CopySystemProxy(stagedProxy);
                Log(onStep, "Adding droute.dll to the import table of version.dll...");
                PatchFiles.AddLibraryImport(stagedProxy);

                for (int i = 0; i < files.Length; ++i)
                    if (existed[i])
                        File.Copy(files[i].Target, files[i].Staged + ".bak");

                // publish dependencies before the proxy can load them
                Log(onStep, "Publishing Discord patch files...");
                foreach (var file in files)
                {
                    PatchFiles.PublishStagedFile(file.Staged, file.Target);
                    ++publishedCount;
                }
            }
            catch (Exception error)
            {
                Log(onLog, "Client patch installation failed. Rolling back published files...");
                var errors = new List<Exception> { error };
                for (int i = publishedCount - 1; i >= 0; --i)
                {
                    var file = files[i];
                    string backup = file.Staged + ".bak";
                    try
                    {
                        if (existed[i])
                            PatchFiles.PublishStagedFile(backup, file.Target);
                        else
                            File.Delete(file.Target);
                        Log(onLog, $"Rolled back {Path.GetFileName(file.Target)}");
                    }
                    catch (Exception rollbackError)
                    {
                        keepBackup[i] = true;
                        Warn(onWarning, $"Rollback failed for {file.Target}. Backup: {backup}. {rollbackError.Message}");
                        errors.Add(new IOException($"Could not restore {file.Target}. Backup: {backup}", rollbackError));
                    }
                }
                if (errors.Count == 1)
                    Log(onLog, "Client patch rollback completed.");
                if (errors.Count > 1)
                    throw new IOException("Patch installation and rollback failed.\n" +
                        string.Join("\n", errors.ConvertAll(item => item.ToString())), error);
                throw;
            }
            finally
            {
                for (int i = 0; i < files.Length; ++i)
                {
                    string staged = files[i].Staged;
                    Cleanup(staged, onWarning);
                    if (!keepBackup[i])
                        Cleanup(staged + ".bak", onWarning);
                }
            }
        }

        /// <summary>
        /// Removes both components from a standard branch; missing files are ignored.
        /// </summary>
        public static void Uninstall(DiscordBranch branch, Action<int, string> onProgress = null, Action<string> onLog = null,
            Action<string> onStep = null, Action<string> onSuccess = null)
            => UninstallFromRoot(DiscordClient.GetRootDirectory(branch), onProgress, onLog, onStep, onSuccess);

        /// <summary>
        /// Removes Droute from a selected root even if the Discord client is missing.
        /// </summary>
        public static void UninstallFromRoot(string rootDirectory, Action<int, string> onProgress = null,
            Action<string> onLog = null, Action<string> onStep = null, Action<string> onSuccess = null)
        {
            string root = Path.GetFullPath(rootDirectory);
            string appDirectory = null;
            try { appDirectory = DiscordClient.GetLatestAppDirectory(root); }
            catch (DirectoryNotFoundException) { }

            Log(onLog, $"Target: {appDirectory ?? root}");
            Report(onProgress, 15, "Removing Squirrel Hook...");
            if (SquirrelHookInstaller.Uninstall(root, onStep))
                Log(onSuccess, "Squirrel Hook removed!");

            if (appDirectory == null)
                return;

            Report(onProgress, 50, "Removing Discord patch...");
            UninstallPatch(appDirectory, onStep, onSuccess);
        }

        /// <summary>Removes both components from the resolved installation; close discord first.</summary>
        /// <exception cref="IOException">A target file could not be deleted.</exception>
        public static void Uninstall(DiscordInstallation installation, Action<int, string> onProgress = null,
            Action<string> onLog = null, Action<string> onStep = null, Action<string> onSuccess = null)
        {
            if (installation == null)
                throw new ArgumentNullException(nameof(installation));

            Log(onLog, $"Target: {installation.AppDirectory}");
            Report(onProgress, 15, "Removing Squirrel Hook...");
            if (SquirrelHookInstaller.Uninstall(installation.RootDirectory, onStep))
                Log(onSuccess, "Squirrel Hook removed!");
            Report(onProgress, 50, "Removing Discord patch...");
            UninstallPatch(installation.AppDirectory, onStep, onSuccess);
        }

        /// <summary>
        /// Removes only the app patch; A missing app directory or patch is ignored.
        /// </summary>
        public static void UninstallPatch(string appDirectory, Action<string> onStep = null, Action<string> onSuccess = null)
        {
            if (string.IsNullOrWhiteSpace(appDirectory))
                throw new ArgumentException("App directory is required.", nameof(appDirectory));

            if (!Directory.Exists(appDirectory))
                return;

            string proxyPath = GetProxyPath(appDirectory);
            string libraryPath = GetNativeLibraryPath(appDirectory);
            string weavePath = GetWeaveLibraryPath(appDirectory);

            bool removed = RemoveFile(proxyPath, onStep);
            removed |= RemoveFile(libraryPath, onStep);
            removed |= RemoveFile(weavePath, onStep);
            if (removed)
                Log(onSuccess, "Discord patch removed!");
        }
    }
}
