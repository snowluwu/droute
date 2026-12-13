using System;
using System.IO;

namespace Droute.Core
{
    /// <summary>
    /// Manages the current user's explicitly named Discord Droute shortcuts.
    /// </summary>
    public static class DrouteShortcuts
    {
        private const string Description = "Launch Discord with Droute";
        private const string LegacyDescription = "Launch Discord through Droute";

        public static void Apply(Discord discord, bool desktop, bool startMenu)
            => Apply(discord, desktop, startMenu, null);

        public static void Apply(Discord discord, bool desktop, bool startMenu, Action<string> info)
        {
            Update(Environment.SpecialFolder.DesktopDirectory, desktop, discord, info);
            Update(Environment.SpecialFolder.Programs, startMenu, discord, info);
        }

        public static void Remove() => Remove(null);

        public static void Remove(Action<string> info)
        {
            Apply(null, false, false, info);
        }

        private static void Update(Environment.SpecialFolder folder, bool create, Discord discord, Action<string> info)
        {
            string directory = Environment.GetFolderPath(folder);
            if (string.IsNullOrEmpty(directory))
            {
                if (create)
                    throw new DirectoryNotFoundException($"Cannot locate {folder}.");
                return;
            }

            UpdateShortcut(Path.Combine(directory, "Discord Droute.lnk"), create ? discord.ExecutablePath : null, info);
        }

        private static void UpdateShortcut(string path, string icon, Action<string> info)
        {
            bool exists = File.Exists(path);
            if (!exists && icon == null)
                return;

            if (exists)
            {
                ShellShortcut existing = ShellShortcut.Read(path);
                if (!IsDrouteShortcut(existing.TargetPath, existing.Description))
                {
                    if (icon != null)
                        throw new IOException($"Another shortcut already exists at {path}.");
                    return;
                }
            }

            if (icon == null)
            {
                info?.Invoke($"Removing shortcut: {path}...");
                File.Delete(path);
                return;
            }

            string action = exists ? "Updating" : "Creating";
            info?.Invoke($"{action} shortcut: {path}...");
            new ShellShortcut(path)
            {
                Description = Description,
                TargetPath = Installation.LauncherPath,
                WorkingDirectory = Installation.DirectoryPath,
                IconLocation = icon + ",0"
            }.Save();
        }

        private static bool IsDrouteShortcut(string target, string description)
        {
            return string.Equals(target, Installation.LauncherPath, StringComparison.OrdinalIgnoreCase) &&
                (description == Description || description == LegacyDescription);
        }
    }
}
