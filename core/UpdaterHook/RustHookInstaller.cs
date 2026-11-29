using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using Droute.Core.Discord;
using Droute.Core.Installation;
using DiscordClient = Droute.Core.Discord.Discord;
using static Droute.Core.Installation.PatchFiles;

namespace Droute.Core.UpdaterHook
{
    internal static class RustHookInstaller
    {
        private static readonly string[] ManagedNames =
        {
            PatchInstaller.WeaveLibraryFileName,
            PatchInstaller.NativeLibraryFileName,
            PatchInstaller.ProxyFileName,
            "kernel32.dll",
            "Droute.Updater.manifest"
        };

        private static readonly Lazy<string> AppManifest = new Lazy<string>(() => ReadManifestResource("Discord.exe.manifest"));
        private static readonly Lazy<string> AssemblyManifest = new Lazy<string>(() => ReadManifestResource("Droute.Updater.manifest"));

        private static string ReadManifestResource(string fileName)
        {
            var assembly = Assembly.GetExecutingAssembly();
            string resourceName = "Droute.Core.UpdaterHook.Resources." + fileName;
            using (Stream stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                    throw new InvalidOperationException("Missing embedded manifest resource: " + resourceName);
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                    return reader.ReadToEnd();
            }
        }

        private static bool IsOwned(string manifestPath)
            => File.Exists(manifestPath) && File.ReadAllText(manifestPath) == AppManifest.Value;

        internal static void Validate(DiscordInstallation installation)
        {
            string root = installation.RootDirectory;
            string executable = Path.Combine(root, DiscordClient.GetProcessName(installation.Branch) + ".exe");
            if (!File.Exists(executable))
                throw new FileNotFoundException("Discord updater not found.", executable);

            string manifest = executable + ".manifest";
            if (File.Exists(manifest) && !IsOwned(manifest))
                throw new IOException("Discord already has an external manifest; it was not changed.");
        }

        internal static void Install(DiscordInstallation installation, InstallationFiles files,
            Action<string> onWarning = null, Action<string> onLog = null)
        {
            Validate(installation);

            string root = installation.RootDirectory;
            string manifest = Path.Combine(root, DiscordClient.GetProcessName(installation.Branch) + ".exe.manifest");
            string[] targets =
            {
                Path.Combine(root, ManagedNames[0]),
                Path.Combine(root, ManagedNames[1]),
                Path.Combine(root, ManagedNames[2]),
                Path.Combine(root, ManagedNames[3]),
                Path.Combine(root, ManagedNames[4]),
                manifest
            };

            string suffix = CreateStagingSuffix();
            string[] staged = Array.ConvertAll(targets, p => p + suffix);
            string[] backups = Array.ConvertAll(targets, p => p + suffix + ".bak");
            bool[] existed = Array.ConvertAll(targets, File.Exists);
            bool[] published = new bool[targets.Length];
            bool[] keepBackup = new bool[targets.Length];

            try
            {
                File.WriteAllBytes(staged[0], files.WeaveLibrary);
                File.WriteAllBytes(staged[1], files.NativeLibrary);
                CopySystemProxy(staged[2]);
                AddLibraryImport(staged[2]);
                CopySystemProxy(staged[3], "kernel32.dll");
                AddLibraryImport(staged[3]);
                File.WriteAllText(staged[4], AssemblyManifest.Value, new UTF8Encoding(false));
                File.WriteAllText(staged[5], AppManifest.Value, new UTF8Encoding(false));

                for (int i = 0; i < targets.Length; i++)
                    if (existed[i])
                        File.Copy(targets[i], backups[i]);

                for (int i = 0; i < targets.Length; i++)
                {
                    PublishStagedFile(staged[i], targets[i]);
                    published[i] = true;
                }
            }
            catch (Exception error)
            {
                var errors = new List<Exception> { error };
                for (int i = targets.Length - 1; i >= 0; i--)
                {
                    if (!published[i])
                        continue;

                    try
                    {
                        if (existed[i])
                            PublishStagedFile(backups[i], targets[i]);
                        else
                            File.Delete(targets[i]);
                    }
                    catch (Exception rollback)
                    {
                        keepBackup[i] = true;
                        errors.Add(new IOException("Could not restore " + targets[i] + "; backup: " + backups[i], rollback));
                    }
                }

                if (errors.Count > 1)
                    throw new IOException("Updater installation and rollback failed.\n" +
                        string.Join("\n", errors.ConvertAll(item => item.ToString())), error);
                throw;
            }
            finally
            {
                for (int i = 0; i < targets.Length; i++)
                {
                    Cleanup(staged[i], onWarning);
                    if (!keepBackup[i])
                        Cleanup(backups[i], onWarning);
                }
            }
        }

        internal static void Uninstall(string rootDirectory, DiscordBranch branch, Action<string> onLog = null)
        {
            if (!Directory.Exists(rootDirectory))
                return;

            string manifest = Path.Combine(rootDirectory, DiscordClient.GetProcessName(branch) + ".exe.manifest");
            UninstallManifest(rootDirectory, manifest);
        }

        internal static void UninstallFromRoot(string rootDirectory, Action<string> onLog = null)
        {
            if (!Directory.Exists(rootDirectory))
                return;

            foreach (DiscordBranch branch in Enum.GetValues(typeof(DiscordBranch)))
            {
                string manifest = Path.Combine(rootDirectory, DiscordClient.GetProcessName(branch) + ".exe.manifest");
                if (IsOwned(manifest))
                {
                    UninstallManifest(rootDirectory, manifest);
                    return;
                }
            }
        }

        private static void UninstallManifest(string rootDirectory, string manifest)
        {
            if (!IsOwned(manifest))
                return;

            // Disable redirection before removing any dependencies.
            File.Delete(manifest);
            foreach (string name in ManagedNames)
                File.Delete(Path.Combine(rootDirectory, name));
        }
    }
}
