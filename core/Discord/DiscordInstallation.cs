using System;
using System.IO;

namespace Droute.Core.Discord
{
    /// <summary>
    /// Paths resolved for one discord version; open again after discord updates.
    /// </summary>
    public sealed class DiscordInstallation
    {
        public DiscordBranch Branch { get; }
        public string RootDirectory { get; }
        public string AppDirectory { get; }
        public string ExecutablePath { get; }

        private DiscordInstallation(DiscordBranch branch, string rootDirectory, string appDirectory)
        {
            Branch = branch;
            RootDirectory = rootDirectory;
            AppDirectory = appDirectory;
            ExecutablePath = Path.Combine(appDirectory, Discord.GetProcessName(branch) + ".exe");
        }

        /// <summary>Resolves a standard or custom root directory using an explicit branch.</summary>
        /// <exception cref="DirectoryNotFoundException">No app version exists in the root directory.</exception>
        public static DiscordInstallation Open(string rootDirectory, DiscordBranch branch)
        {
            Discord.GetProcessName(branch);

            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Root directory is required.", nameof(rootDirectory));

            string root = Path.GetFullPath(rootDirectory);
            return new DiscordInstallation(branch, root, Discord.GetLatestAppDirectory(root));
        }

        /// <summary>Identifies the branch by its client executable in the latest app directory.</summary>
        public static DiscordInstallation Open(string rootDirectory)
        {
            if (string.IsNullOrWhiteSpace(rootDirectory))
                throw new ArgumentException("Root directory is required.", nameof(rootDirectory));

            string root = Path.GetFullPath(rootDirectory);
            string appDirectory = Discord.GetLatestAppDirectory(root);
            DiscordInstallation installation = null;

            foreach (DiscordBranch branch in Enum.GetValues(typeof(DiscordBranch)))
            {
                var candidate = new DiscordInstallation(branch, root, appDirectory);
                if (!File.Exists(candidate.ExecutablePath))
                    continue;

                if (installation != null)
                    throw new InvalidDataException("The app directory contains executables for multiple Discord branches.");

                installation = candidate;
            }

            return installation ?? throw new FileNotFoundException($"No Discord client executable found in {appDirectory}.");
        }
    }
}
