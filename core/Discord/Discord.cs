using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Droute.Core.Discord
{
    public static class Discord
    {
        /// <summary>Lists the Discord branches whose root directories exist.</summary>
        public static List<DiscordBranch> GetInstalledBranches()
        {
            var result = new List<DiscordBranch>();

            foreach (DiscordBranch branch in Enum.GetValues(typeof(DiscordBranch)))
            {
                if (Directory.Exists(GetRootDirectory(branch)))
                    result.Add(branch);
            }

            return result;
        }

        /// <summary>Builds the root directory path for a Discord branch from LocalAppData.</summary>
        /// <returns>A non-null path, regardless of whether the directory exists.</returns>
        /// <exception cref="ArgumentOutOfRangeException">The branch is unknown.</exception>
        /// <exception cref="DirectoryNotFoundException">LocalAppData is unavailable.</exception>
        public static string GetRootDirectory(DiscordBranch branch)
        {
            string name = GetProcessName(branch);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (string.IsNullOrEmpty(localAppData))
                throw new DirectoryNotFoundException("LocalAppData is unavailable.");

            return Path.Combine(localAppData, name);
        }

        /// <summary>Returns the app directory with the highest parseable version.</summary>
        /// <exception cref="ArgumentException">The root path is blank.</exception>
        /// <exception cref="DirectoryNotFoundException">The root is missing or contains no valid app version directories.</exception>
        public static string GetLatestAppDirectory(string branchRoot)
        {
            if (string.IsNullOrWhiteSpace(branchRoot))
                throw new ArgumentException("Root directory is required.", nameof(branchRoot));

            if (!Directory.Exists(branchRoot))
                throw new DirectoryNotFoundException($"Discord root directory not found: {branchRoot}");

            string latestPath = null;
            Version latestVersion = null;

            foreach (string path in Directory.EnumerateDirectories(branchRoot, "app-*"))
            {
                if (Version.TryParse(Path.GetFileName(path).Substring(4), out Version version) &&
                    (latestVersion == null || version > latestVersion))
                {
                    latestVersion = version;
                    latestPath = path;
                }
            }

            if (latestPath == null)
                throw new DirectoryNotFoundException("No valid version directories found in the branch root!");

            return latestPath;
        }

        /// <summary>Builds the executable path for the branch in its latest app directory.</summary>
        /// <returns>The expected path, regardless of whether the executable exists.</returns>
        public static string GetExecutablePath(string branchRoot, DiscordBranch branch)
        {
            string name = GetProcessName(branch);
            return Path.Combine(GetLatestAppDirectory(branchRoot), name + ".exe");
        }

        /// <summary>Returns the process name for the branch without the .exe extension.</summary>
        /// <exception cref="ArgumentOutOfRangeException">The branch is unknown.</exception>
        public static string GetProcessName(DiscordBranch branch)
        {
            switch (branch)
            {
                case DiscordBranch.Stable:
                    return "Discord";

                case DiscordBranch.Canary:
                    return "DiscordCanary";

                case DiscordBranch.PTB:
                    return "DiscordPTB";

                default:
                    throw new ArgumentOutOfRangeException(nameof(branch), branch, "Unknown Discord branch.");
            }
        }

        /// <summary>
        /// Checks whether any running process has the branch's process name.
        /// </summary>
        public static bool IsRunning(DiscordBranch branch, string rootDirectory = null)
        {
            string processName = GetProcessName(branch);
            var processes = Process.GetProcessesByName(processName);

            try
            {
                foreach (var process in processes)
                    if (rootDirectory == null || IsClientInRoot(process, rootDirectory))
                        return true;

                return false;
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }
        }

        /// <summary>
        /// Requests termination of processes with the branch's process name.
        /// </summary>
        public static void Kill(DiscordBranch branch, string rootDirectory = null)
        {
            string processName = GetProcessName(branch);
            var processes = Process.GetProcessesByName(processName);

            try
            {
                foreach (var process in processes)
                {
                    try
                    {
                        if (!process.HasExited && (rootDirectory == null || IsClientInRoot(process, rootDirectory)))
                            process.Kill();
                    }
                    catch (InvalidOperationException) when (process.HasExited)
                    {
                        // the process exited between the check and kill
                    }
                    catch (Win32Exception ex) when (ex.NativeErrorCode == 5 && process.HasExited)
                    {
                        // windows also returns access denied for a terminated process
                    }
                }
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }
        }

        private static bool IsClientInRoot(Process process, string rootDirectory)
        {
            try
            {
                if (process.HasExited)
                    return false;

                string appDirectory = Path.GetDirectoryName(process.MainModule.FileName);
                string appName = Path.GetFileName(appDirectory);
                return appName.StartsWith("app-", StringComparison.OrdinalIgnoreCase) &&
                    Version.TryParse(appName.Substring(4), out _) &&
                    string.Equals(Path.GetDirectoryName(appDirectory),
                        Path.GetFullPath(rootDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        StringComparison.OrdinalIgnoreCase);
            }
            catch (InvalidOperationException) when (process.HasExited) { return false; }
            catch (Win32Exception) when (process.HasExited) { return false; }
        }

        /// <summary>Resolves the installation paths for the latest app version of a Discord branch.</summary>
        /// <exception cref="DirectoryNotFoundException">The root is missing or contains no valid app version directories.</exception>
        public static DiscordInstallation GetInstallation(DiscordBranch branch)
            => DiscordInstallation.Open(GetRootDirectory(branch), branch);

        /// <summary>Retries termination of the branch's processes within the specified time budget.</summary>
        /// <returns><see langword="true"/> if no matching process is found after a termination attempt.</returns>
        public static bool KillAndWait(DiscordBranch branch, int timeoutMs = 5000, int retryIntervalMs = 150, string rootDirectory = null)
        {
            if (timeoutMs < 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutMs));

            if (retryIntervalMs <= 0)
                throw new ArgumentOutOfRangeException(nameof(retryIntervalMs));

            var clock = Stopwatch.StartNew();

            do
            {
                Kill(branch, rootDirectory);

                if (!IsRunning(branch, rootDirectory))
                    return true;

                int remainingMs = timeoutMs - (int)clock.ElapsedMilliseconds;
                if (remainingMs <= 0)
                    break;

                Thread.Sleep(Math.Min(retryIntervalMs, remainingMs));
            }
            while (clock.ElapsedMilliseconds < timeoutMs);

            return !IsRunning(branch, rootDirectory);
        }

        /// <summary>Checks whether the root directory name and executable file name match the same Discord branch.</summary>
        /// <remarks>Compares both names case-insensitively.</remarks>
        public static bool IsTargetExecutable(string rootDirectory, string exeName)
        {
            if (string.IsNullOrEmpty(rootDirectory) || string.IsNullOrWhiteSpace(exeName))
                return false;

            string directoryName = Path.GetFileName(rootDirectory.TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            string executableName = Path.GetFileName(exeName.Trim().Trim('"'));

            foreach (DiscordBranch branch in Enum.GetValues(typeof(DiscordBranch)))
            {
                string name = GetProcessName(branch);
                if (name.Equals(directoryName, StringComparison.OrdinalIgnoreCase))
                    return (name + ".exe").Equals(executableName, StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>Starts the branch's executable from its latest app directory.</summary>
        /// <exception cref="FileNotFoundException">The expected executable is missing.</exception>
        public static void Launch(DiscordBranch branch, string rootDirectory = null)
        {
            string branchRoot = rootDirectory ?? GetRootDirectory(branch);
            string executablePath = GetExecutablePath(branchRoot, branch);

            if (!File.Exists(executablePath))
                throw new FileNotFoundException("Discord executable not found!", executablePath);

            Process.Start(executablePath);
        }
    }
}
