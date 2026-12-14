using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace Droute.Core
{
    /// <summary>
    /// A launch target resolved from the current installation on disk.
    /// </summary>
    public sealed class Discord
    {
        public string RootDirectory { get; }
        public string ExecutablePath { get; }
        public DiscordBranch? Branch { get; }

        private Discord(string root, string executable, DiscordBranch? branch)
        {
            RootDirectory = root;
            ExecutablePath = executable;
            Branch = branch;
        }

        /// <summary>
        /// Finds the executable for the selected target without changing any files.
        /// </summary>
        public static Discord Resolve(Settings settings)
        {
            if (settings == null)
                throw new ArgumentNullException(nameof(settings));

            switch (settings.LaunchTarget)
            {
                case LaunchTarget.Standard:
                    return FindLatest(GetRoot(settings.DiscordBranch), settings.DiscordBranch);

                case LaunchTarget.Custom:
                    if (string.IsNullOrWhiteSpace(settings.CustomDiscordDirectory))
                        throw new ArgumentException("Custom Discord directory is required.", nameof(settings));
                    return FindLatest(Path.GetFullPath(settings.CustomDiscordDirectory), null);

                default:
                    throw new ArgumentOutOfRangeException(nameof(settings.LaunchTarget));
            }
        }

        private static string GetRoot(DiscordBranch branch)
        {
            switch (branch)
            {
                case DiscordBranch.Stable:
                    return Path.Combine(Installation.LocalAppData, "Discord");
                case DiscordBranch.Canary:
                    return Path.Combine(Installation.LocalAppData, "DiscordCanary");
                default:
                    throw new ArgumentOutOfRangeException(nameof(branch));
            }
        }

        private static Discord FindLatest(string root, DiscordBranch? branch)
        {
            const string prefix = "phoenix-";
            var versions = Directory.EnumerateDirectories(root, prefix + "*")
                .Select(path => new
                {
                    Path = path,
                    Version = Version.TryParse(Path.GetFileName(path).Substring(prefix.Length), out var version) ? version : null
                })
                .Where(app => app.Version != null)
                .OrderByDescending(app => app.Version);

            foreach (var app in versions)
            {
                string directory = app.Path;
                string stable = Path.Combine(directory, "Discord.exe");
                string canary = Path.Combine(directory, "DiscordCanary.exe");

                bool hasStable = branch != DiscordBranch.Canary && File.Exists(stable);
                bool hasCanary = branch != DiscordBranch.Stable && File.Exists(canary);

                if (!hasStable && !hasCanary)
                    continue;

                if (hasStable && hasCanary)
                    throw new InvalidDataException($"Multiple Discord branches found in {directory}.");

                return hasStable
                    ? new Discord(root, stable, DiscordBranch.Stable)
                    : new Discord(root, canary, DiscordBranch.Canary);
            }

            throw new FileNotFoundException($"Discord was not found in {root}. Select the Discord root folder.");
        }

        /// <summary>
        /// Starts the selected executable in its own directory. The caller disposes the returned process.
        /// </summary>
        public Process Launch()
        {
            var startInfo = new ProcessStartInfo(ExecutablePath)
            {
                WorkingDirectory = Path.GetDirectoryName(ExecutablePath),
                UseShellExecute = false
            };
            return Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start the application.");
        }

        /// <summary>
        /// Returns the number of failed starts cleared for this Phoenix build.
        /// </summary>
        public int ResetFailedStarts() => PhoenixBootState.ResetFailedStarts(this);

        public bool IsRunning()
            => FindProcesses(false);

        /// <summary>
        /// Stops processes running from this executable and waits for them to exit.
        /// </summary>
        public bool Close(int timeoutMs = 5000)
        {
            if (timeoutMs < 0)
                throw new ArgumentOutOfRangeException(nameof(timeoutMs));

            var clock = Stopwatch.StartNew();
            while (FindProcesses(true))
            {
                long remaining = timeoutMs - clock.ElapsedMilliseconds;
                if (remaining <= 0)
                    return !IsRunning();
                Thread.Sleep((int)Math.Min(150, remaining));
            }
            return true;
        }

        private bool FindProcesses(bool stop)
        {
            var processes = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(ExecutablePath));
            bool found = false;

            try
            {
                foreach (var process in processes)
                {
                    try
                    {
                        if (process.HasExited || !string.Equals(process.MainModule.FileName, ExecutablePath,
                            StringComparison.OrdinalIgnoreCase))
                            continue;

                        if (!stop)
                            return true;

                        process.Kill();
                        found = true;
                    }
                    catch (InvalidOperationException) when (process.HasExited) { }
                    catch (Win32Exception) when (process.HasExited) { }
                }
                return found;
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }
        }
    }
}
