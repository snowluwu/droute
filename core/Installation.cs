using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Droute.Core
{
    /// <summary>
    /// Manages the files shared by all launch targets.
    /// </summary>
    public static class Installation
    {
        internal static string LocalAppData
        {
            get
            {
                string path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (string.IsNullOrEmpty(path))
                    throw new DirectoryNotFoundException("LocalAppData is unavailable.");
                return path;
            }
        }

        public static string DirectoryPath => Path.Combine(LocalAppData, "droute");
        public static string LauncherPath => Path.Combine(DirectoryPath, "drun.exe");
        public static string SunbirdPath => Path.Combine(LocalAppData, "sunbird", "phoenix.dll");
        private static string NativePath => Path.Combine(DirectoryPath, "droute.dll");
        private static string WeavePath => Path.Combine(DirectoryPath, "weave_proxy.dll");

        public static bool IsInstalled => File.Exists(LauncherPath) && File.Exists(NativePath) && File.Exists(WeavePath);
        public static bool HasInstalledFiles => File.Exists(LauncherPath) || File.Exists(NativePath) || File.Exists(WeavePath);

        /// <summary>
        /// Publishes the launcher last and restores previous files if an update fails.
        /// </summary>
        public static void Install(byte[] droute, byte[] weave, byte[] launcher)
            => Install(droute, weave, launcher, null);

        public static void Install(byte[] droute, byte[] weave, byte[] launcher, Action<string> info)
            => Install(droute, weave, launcher, info, info);

        public static void Install(byte[] droute, byte[] weave, byte[] launcher, Action<string> info, Action<string> warn)
        {
            if (droute == null || droute.Length == 0)
                throw new ArgumentException("Droute library is required.", nameof(droute));
            if (weave == null || weave.Length == 0)
                throw new ArgumentException("Weave library is required.", nameof(weave));
            if (launcher == null || launcher.Length == 0)
                throw new ArgumentException("Launcher is required.", nameof(launcher));

            Directory.CreateDirectory(DirectoryPath);
            using (AcquireLock())
            {
                var files = new[]
                {
                    new { Path = WeavePath, Data = weave },
                    new { Path = NativePath, Data = droute },
                    new { Path = LauncherPath, Data = launcher }
                };
                string suffix = "." + Guid.NewGuid().ToString("N") + ".tmp";
                int published = 0;
                try
                {
                    foreach (var file in files)
                    {
                        Report(info, $"Extracting {Path.GetFileName(file.Path)}...");
                        File.WriteAllBytes(file.Path + suffix, file.Data);
                    }


                    foreach (var file in files)
                    {
                        string staged = file.Path + suffix;
                        if (File.Exists(file.Path))
                            File.Replace(staged, file.Path, staged + ".bak");
                        else
                            File.Move(staged, file.Path);
                        published++;
                    }
                }
                catch (Exception error)
                {
                    var errors = new List<Exception> { error };
                    if (published > 0)
                        Report(warn, "Installation failed. Rolling back published files...");
                    while (published > 0)
                    {
                        string path = files[--published].Path;
                        string backup = path + suffix + ".bak";
                        try
                        {
                            if (File.Exists(backup))
                                File.Replace(backup, path, null);
                            else
                                File.Delete(path);
                            Report(info, $"Rolled back {Path.GetFileName(path)}!");
                        }
                        catch (Exception rollbackError)
                        {
                            errors.Add(rollbackError);
                        }
                    }
                    if (errors.Count > 1)
                        throw new AggregateException("Could not restore all Droute files.", errors);
                    throw;
                }
                finally
                {
                    foreach (var file in files)
                    {
                        Cleanup(file.Path + suffix);
                        if (published == files.Length)
                            Cleanup(file.Path + suffix + ".bak");
                    }
                }
            }
        }

        // A broken output stream must never interrupt file replacement or rollback.
        private static void Report(Action<string> info, string message)
        {
            try { info?.Invoke(message); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex); }
        }

        private static void Cleanup(string path)
        {
            try { File.Delete(path); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static FileStream AcquireLock()
            => new FileStream(Path.Combine(DirectoryPath, ".install.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

        /// <summary>
        /// Removes Droute binaries even if Discord has already been removed.
        /// </summary>
        public static void Uninstall() => Uninstall(null);

        public static void Uninstall(Action<string> info)
        {
            if (!Directory.Exists(DirectoryPath))
                return;

            using (AcquireLock())
            {
                foreach (string path in new[] { NativePath, WeavePath, LauncherPath })
                {
                    Report(info, $"Removing {Path.GetFileName(path)}...");
                    DeleteWithRetry(path);
                }
            }
        }

        private static void DeleteWithRetry(string path)
        {
            const int timeoutMs = 3000;
            const int retryIntervalMs = 150;
            var elapsed = Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    File.Delete(path);
                    return;
                }
                catch (Exception ex) when (IsFileAccessError(ex) && elapsed.ElapsedMilliseconds < timeoutMs)
                {
                    Thread.Sleep(retryIntervalMs);
                }
            }
        }

        private static bool IsFileAccessError(Exception error)
        {
            const int accessDenied = unchecked((int)0x80070005);
            const int sharingViolation = unchecked((int)0x80070020);
            const int lockViolation = unchecked((int)0x80070021);
            return error.HResult == accessDenied || error.HResult == sharingViolation || error.HResult == lockViolation;
        }
    }
}
