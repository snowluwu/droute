using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace Droute.Core
{
    /// <summary>
    /// Manages Droute integration with existing Discord shortcuts and Windows startup entries,
    /// persisting backup metadata in the Droute AppData directory for clean restoration on uninstall.
    /// </summary>
    public static class DrouteIntegration
    {
        private const string StartupEntryName = "Droute";
        private const string ExplicitShortcutFileName = "Discord Droute.lnk";

        public static string StateFilePath => Path.Combine(Installation.DirectoryPath, "integration.xml");

        /// <summary>
        /// Replaces existing user Discord shortcuts with Droute's launcher while backing up their original targets.
        /// </summary>
        public static void ReplaceDiscordShortcuts(Discord discord, Action<string> info = null)
        {
            if (discord == null)
                throw new ArgumentNullException(nameof(discord));

            IntegrationState state = LoadState();
            var backedUp = new HashSet<string>(
                state.Shortcuts.Select(s => s.Path),
                StringComparer.OrdinalIgnoreCase);

            foreach (string path in ShellShortcut.EnumerateUserShortcuts())
            {
                if (string.Equals(Path.GetFileName(path), ExplicitShortcutFileName, StringComparison.OrdinalIgnoreCase))
                    continue;

                ShellShortcut current;
                try
                {
                    current = ShellShortcut.Read(path);
                }
                catch
                {
                    continue;
                }

                if (!IsDiscordTarget(current.TargetPath, current.Arguments, discord))
                    continue;

                if (backedUp.Add(current.Path))
                {
                    state.Shortcuts.Add(current);
                    SaveState(state);
                }

                info?.Invoke($"Replacing Discord shortcut: {current.Path}...");
                string originalIcon = current.IconLocation;
                if (string.IsNullOrWhiteSpace(originalIcon) || originalIcon.Trim() == ",0")
                    originalIcon = current.TargetPath + ",0";

                var updated = new ShellShortcut(current.Path)
                {
                    TargetPath = Installation.LauncherPath,
                    WorkingDirectory = Installation.DirectoryPath,
                    Arguments = string.Empty,
                    IconLocation = originalIcon,
                    Description = string.IsNullOrWhiteSpace(current.Description)
                        ? "Launch Discord with Droute"
                        : current.Description,
                    WindowStyle = current.WindowStyle,
                    Hotkey = current.Hotkey
                };
                updated.Save();
            }
        }

        /// <summary>
        /// Restores any Discord shortcuts previously replaced by Droute.
        /// </summary>
        public static void RestoreDiscordShortcuts(Action<string> info = null)
        {
            IntegrationState state = LoadState();
            if (state.Shortcuts.Count == 0)
                return;

            foreach (ShellShortcut backup in state.Shortcuts)
            {
                if (!File.Exists(backup.Path))
                    continue;

                info?.Invoke($"Restoring shortcut: {backup.Path}...");
                backup.Save();
            }

            state.Shortcuts.Clear();
            SaveState(state);
        }

        /// <summary>
        /// Adds Droute's launcher to Windows startup and backs up/removes Discord's own startup entries.
        /// </summary>
        public static void EnableStartup(Discord discord, Action<string> info = null)
        {
            if (discord == null)
                throw new ArgumentNullException(nameof(discord));

            IntegrationState state = LoadState();

            foreach (StartupEntry entry in StartupManager.GetCurrentUserEntries())
            {
                if (string.Equals(entry.Name, StartupEntryName, StringComparison.OrdinalIgnoreCase) ||
                    IsSamePath(entry.TargetPath, Installation.LauncherPath))
                {
                    continue;
                }

                if (!IsDiscordTarget(entry.TargetPath, entry.Arguments, discord))
                    continue;

                bool alreadyBackedUp = state.StartupEntries.Any(
                    saved => saved.Source == entry.Source &&
                             string.Equals(saved.Name, entry.Name, StringComparison.OrdinalIgnoreCase));

                if (!alreadyBackedUp)
                {
                    state.StartupEntries.Add(entry);
                    SaveState(state);
                }

                info?.Invoke($"Removing Discord startup entry: {entry.Name}...");
                StartupManager.RemoveEntry(entry);
            }

            info?.Invoke("Adding Droute launcher to startup...");
            StartupManager.SetRegistryEntry(
                StartupEntryName,
                $"\"{Installation.LauncherPath}\"",
                enabled: true,
                source: StartupSource.CurrentUserRun);
        }

        /// <summary>
        /// Removes Droute's launcher from Windows startup and restores previously backed-up Discord startup entries.
        /// </summary>
        public static void DisableStartup(Action<string> info = null)
        {
            if (StartupManager.GetRegistryEntry(StartupSource.CurrentUserRun, StartupEntryName) != null)
            {
                info?.Invoke("Removing Droute launcher from startup...");
                StartupManager.RemoveRegistryEntry(StartupEntryName, StartupSource.CurrentUserRun);
            }

            IntegrationState state = LoadState();
            if (state.StartupEntries.Count == 0)
                return;

            foreach (StartupEntry backup in state.StartupEntries)
            {
                info?.Invoke($"Restoring Discord startup entry: {backup.Name}...");
                StartupManager.RestoreEntry(backup);
            }

            state.StartupEntries.Clear();
            SaveState(state);
        }

        /// <summary>
        /// Restores all Discord shortcuts and startup entries modified by Droute.
        /// </summary>
        public static void RestoreAll(Action<string> info = null)
        {
            RestoreDiscordShortcuts(info);
            DisableStartup(info);
        }

        private static bool IsDiscordTarget(string targetPath, string arguments, Discord discord)
        {
            if (discord == null || string.IsNullOrWhiteSpace(targetPath))
                return false;

            string fullTarget;
            try
            {
                fullTarget = Path.GetFullPath(Environment.ExpandEnvironmentVariables(targetPath));
            }
            catch
            {
                return false;
            }

            if (IsSamePath(fullTarget, Installation.LauncherPath))
                return false;

            string fileName = Path.GetFileName(fullTarget);
            string args = arguments ?? string.Empty;

            string root = Path.GetFullPath(discord.RootDirectory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (!fullTarget.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                return false;

            string executableName = Path.GetFileName(discord.ExecutablePath);
            if (string.Equals(fileName, executableName, StringComparison.OrdinalIgnoreCase))
                return true;

            return IsSamePath(fullTarget, Path.Combine(root, "Update.exe")) &&
                args.IndexOf(executableName, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsSamePath(string left, string right)
        {
            if (string.IsNullOrWhiteSpace(left) || string.IsNullOrWhiteSpace(right))
                return false;

            try
            {
                return string.Equals(
                    Path.GetFullPath(left).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    Path.GetFullPath(right).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static IntegrationState LoadState()
        {
            var state = new IntegrationState();
            if (!File.Exists(StateFilePath))
                return state;

            XDocument doc = XDocument.Load(StateFilePath);
            XElement root = doc.Root;
            if (root == null)
                return state;

            XElement shortcutsElement = root.Element("Shortcuts");
            if (shortcutsElement != null)
            {
                foreach (XElement item in shortcutsElement.Elements("Shortcut"))
                    state.Shortcuts.Add(ReadShortcut(item));
            }

            XElement startupElement = root.Element("StartupEntries");
            if (startupElement != null)
            {
                foreach (XElement item in startupElement.Elements("Entry"))
                {
                    if (!Enum.TryParse((string)item.Attribute("Source"), out StartupSource source))
                        continue;

                    string approvedBase64 = (string)item.Element("ApprovedState");
                    byte[] approved = string.IsNullOrEmpty(approvedBase64)
                        ? null
                        : Convert.FromBase64String(approvedBase64);

                    XElement shortcutNode = item.Element("Shortcut");
                    state.StartupEntries.Add(new StartupEntry
                    {
                        Source = source,
                        Name = (string)item.Element("Name") ?? string.Empty,
                        Command = (string)item.Element("Command") ?? string.Empty,
                        TargetPath = (string)item.Element("TargetPath") ?? string.Empty,
                        Arguments = (string)item.Element("Arguments") ?? string.Empty,
                        IsEnabled = bool.TryParse((string)item.Element("IsEnabled"), out bool enabled) ? enabled : true,
                        RawApprovedState = approved,
                        Shortcut = shortcutNode != null ? ReadShortcut(shortcutNode) : null
                    });
                }
            }

            return state;
        }

        private static void SaveState(IntegrationState state)
        {
            if (state.Shortcuts.Count == 0 && state.StartupEntries.Count == 0)
            {
                if (File.Exists(StateFilePath))
                    File.Delete(StateFilePath);
                return;
            }

            Directory.CreateDirectory(Installation.DirectoryPath);

            var doc = new XDocument(
                new XElement("DrouteIntegration",
                    new XElement("Shortcuts", state.Shortcuts.Select(s => WriteShortcut("Shortcut", s))),
                    new XElement("StartupEntries", state.StartupEntries.Select(WriteStartupEntry))));

            string tempPath = StateFilePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            doc.Save(tempPath);
            if (File.Exists(StateFilePath))
                File.Replace(tempPath, StateFilePath, null);
            else
                File.Move(tempPath, StateFilePath);
        }

        private static XElement WriteStartupEntry(StartupEntry entry)
        {
            var element = new XElement("Entry",
                new XAttribute("Source", entry.Source.ToString()),
                new XElement("Name", entry.Name ?? string.Empty),
                new XElement("Command", entry.Command ?? string.Empty),
                new XElement("TargetPath", entry.TargetPath ?? string.Empty),
                new XElement("Arguments", entry.Arguments ?? string.Empty),
                new XElement("IsEnabled", entry.IsEnabled));

            if (entry.RawApprovedState != null && entry.RawApprovedState.Length > 0)
                element.Add(new XElement("ApprovedState", Convert.ToBase64String(entry.RawApprovedState)));

            if (entry.Shortcut != null)
                element.Add(WriteShortcut("Shortcut", entry.Shortcut));

            return element;
        }

        private static XElement WriteShortcut(string elementName, ShellShortcut shortcut)
        {
            return new XElement(elementName,
                new XElement("Path", shortcut.Path ?? string.Empty),
                new XElement("TargetPath", shortcut.TargetPath ?? string.Empty),
                new XElement("Arguments", shortcut.Arguments ?? string.Empty),
                new XElement("WorkingDirectory", shortcut.WorkingDirectory ?? string.Empty),
                new XElement("Description", shortcut.Description ?? string.Empty),
                new XElement("IconLocation", shortcut.IconLocation ?? string.Empty),
                new XElement("WindowStyle", shortcut.WindowStyle),
                new XElement("Hotkey", shortcut.Hotkey ?? string.Empty));
        }

        private static ShellShortcut ReadShortcut(XElement element)
        {
            return new ShellShortcut
            {
                Path = (string)element.Element("Path") ?? string.Empty,
                TargetPath = (string)element.Element("TargetPath") ?? string.Empty,
                Arguments = (string)element.Element("Arguments") ?? string.Empty,
                WorkingDirectory = (string)element.Element("WorkingDirectory") ?? string.Empty,
                Description = (string)element.Element("Description") ?? string.Empty,
                IconLocation = (string)element.Element("IconLocation") ?? string.Empty,
                WindowStyle = int.TryParse((string)element.Element("WindowStyle"), out int style) ? style : 1,
                Hotkey = (string)element.Element("Hotkey") ?? string.Empty
            };
        }

        private sealed class IntegrationState
        {
            public List<ShellShortcut> Shortcuts { get; } = new List<ShellShortcut>();
            public List<StartupEntry> StartupEntries { get; } = new List<StartupEntry>();
        }
    }
}
