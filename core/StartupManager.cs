using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;

namespace Droute.Core
{
    /// <summary>
    /// Identifies where a Windows startup entry is registered.
    /// </summary>
    public enum StartupSource
    {
        CurrentUserRun,
        LocalMachineRun,
        LocalMachineRun32,
        CurrentUserFolder,
        CommonFolder
    }

    /// <summary>
    /// Represents a startup item visible in Windows Task Manager.
    /// </summary>
    public sealed class StartupEntry
    {
        public StartupSource Source { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Command { get; set; } = string.Empty;
        public string TargetPath { get; set; } = string.Empty;
        public string Arguments { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public byte[] RawApprovedState { get; set; }
        public ShellShortcut Shortcut { get; set; }
    }

    /// <summary>
    /// Manages Windows startup entries (Registry Run keys, Startup folders, and Task Manager StartupApproved state).
    /// </summary>
    public static class StartupManager
    {
        private const string RunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string Run32SubKey = @"Software\Wow6432Node\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedRunSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        private const string ApprovedRun32SubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run32";
        private const string ApprovedFolderSubKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder";

        /// <summary>
        /// Returns all startup entries for the current user and optionally the local machine.
        /// </summary>
        public static IReadOnlyList<StartupEntry> GetEntries(bool includeMachine = true)
        {
            var entries = new List<StartupEntry>();
            ReadRegistryEntries(StartupSource.CurrentUserRun, entries);
            ReadFolderEntries(StartupSource.CurrentUserFolder, entries);

            if (includeMachine)
            {
                ReadRegistryEntries(StartupSource.LocalMachineRun, entries);
                ReadRegistryEntries(StartupSource.LocalMachineRun32, entries);
                ReadFolderEntries(StartupSource.CommonFolder, entries);
            }

            return entries;
        }

        /// <summary>
        /// Returns startup entries scoped to the current user (HKCU Run and User Startup folder).
        /// </summary>
        public static IReadOnlyList<StartupEntry> GetCurrentUserEntries() => GetEntries(includeMachine: false);

        /// <summary>
        /// Gets a specific registry startup entry, or null if it does not exist.
        /// </summary>
        public static StartupEntry GetRegistryEntry(StartupSource source, string name)
        {
            if (IsFolderSource(source))
                throw new ArgumentException("Source must be a registry Run location.", nameof(source));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Entry name is required.", nameof(name));

            using (RegistryKey key = OpenRunKey(source, writable: false))
            {
                if (key == null)
                    return null;

                object value = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                if (!(value is string command))
                    return null;

                return CreateRegistryEntry(source, name, command);
            }
        }

        /// <summary>
        /// Creates or updates a registry startup entry and sets its Task Manager enabled state.
        /// </summary>
        public static void SetRegistryEntry(
            string name,
            string command,
            bool enabled = true,
            StartupSource source = StartupSource.CurrentUserRun)
        {
            if (IsFolderSource(source))
                throw new ArgumentException("Source must be a registry Run location.", nameof(source));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Entry name is required.", nameof(name));
            if (string.IsNullOrWhiteSpace(command))
                throw new ArgumentException("Command is required.", nameof(command));

            using (RegistryKey key = CreateRunKey(source))
            {
                key.SetValue(name, command, RegistryValueKind.String);
            }

            SetEnabled(source, name, enabled);
        }

        /// <summary>
        /// Removes a registry startup entry and optionally its StartupApproved state.
        /// </summary>
        public static bool RemoveRegistryEntry(
            string name,
            StartupSource source = StartupSource.CurrentUserRun,
            bool removeApprovedState = true)
        {
            if (IsFolderSource(source))
                throw new ArgumentException("Source must be a registry Run location.", nameof(source));
            if (string.IsNullOrWhiteSpace(name))
                return false;

            bool removed = false;
            using (RegistryKey key = OpenRunKey(source, writable: true))
            {
                if (key != null && key.GetValue(name) != null)
                {
                    key.DeleteValue(name, throwOnMissingValue: false);
                    removed = true;
                }
            }

            if (removeApprovedState)
                DeleteApprovedState(source, name);

            return removed;
        }

        /// <summary>
        /// Enables or disables a startup entry in Task Manager (via StartupApproved).
        /// </summary>
        public static void SetEnabled(StartupSource source, string name, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Entry name is required.", nameof(name));

            if (enabled)
            {
                // Removing a disabled StartupApproved entry (or setting 0x02) marks it enabled in Task Manager.
                // Writing 0x02 explicitly ensures Windows does not fall back to any cached state.
                SetApprovedState(source, name, CreateEnabledBytes());
            }
            else
            {
                SetApprovedState(source, name, CreateDisabledBytes(DateTime.UtcNow));
            }
        }

        /// <summary>
        /// Removes any startup entry (registry Run value or Startup folder shortcut).
        /// </summary>
        public static bool RemoveEntry(StartupEntry entry, bool removeApprovedState = true)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (!IsFolderSource(entry.Source))
                return RemoveRegistryEntry(entry.Name, entry.Source, removeApprovedState);

            string folder = GetFolderPath(entry.Source);
            if (string.IsNullOrEmpty(folder))
                return false;

            string filePath = entry.Shortcut?.Path;
            if (string.IsNullOrEmpty(filePath))
                filePath = Path.Combine(folder, entry.Name);

            bool removed = false;
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                removed = true;
            }

            if (removeApprovedState)
                DeleteApprovedState(entry.Source, Path.GetFileName(filePath));

            return removed;
        }

        /// <summary>
        /// Restores a previously backed-up startup entry, including its Task Manager StartupApproved state.
        /// </summary>
        public static void RestoreEntry(StartupEntry entry)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));

            if (!IsFolderSource(entry.Source))
            {
                using (RegistryKey key = CreateRunKey(entry.Source))
                {
                    key.SetValue(entry.Name, entry.Command ?? string.Empty, RegistryValueKind.String);
                }

                if (entry.RawApprovedState != null && entry.RawApprovedState.Length > 0)
                    SetApprovedState(entry.Source, entry.Name, entry.RawApprovedState);
                else
                    SetEnabled(entry.Source, entry.Name, entry.IsEnabled);

                return;
            }

            if (entry.Shortcut == null)
                throw new InvalidOperationException("Cannot restore a Startup folder entry without shortcut metadata.");

            if (string.IsNullOrEmpty(entry.Shortcut.Path))
            {
                string folder = GetFolderPath(entry.Source);
                if (string.IsNullOrEmpty(folder))
                    throw new DirectoryNotFoundException($"Cannot locate startup folder for {entry.Source}.");
                entry.Shortcut.Path = Path.Combine(folder, entry.Name);
            }

            entry.Shortcut.Save();

            string approvedName = Path.GetFileName(entry.Shortcut.Path);
            if (entry.RawApprovedState != null && entry.RawApprovedState.Length > 0)
                SetApprovedState(entry.Source, approvedName, entry.RawApprovedState);
            else
                SetEnabled(entry.Source, approvedName, entry.IsEnabled);
        }

        public static bool IsFolderSource(StartupSource source)
            => source == StartupSource.CurrentUserFolder || source == StartupSource.CommonFolder;

        /// <summary>
        /// Splits a command-line string into its executable path and arguments.
        /// </summary>
        public static void SplitCommandLine(string command, out string targetPath, out string arguments)
        {
            targetPath = string.Empty;
            arguments = string.Empty;
            if (string.IsNullOrWhiteSpace(command))
                return;

            string trimmed = command.Trim();
            if (trimmed[0] == '"')
            {
                int endQuote = trimmed.IndexOf('"', 1);
                if (endQuote > 1)
                {
                    targetPath = Environment.ExpandEnvironmentVariables(trimmed.Substring(1, endQuote - 1));
                    arguments = trimmed.Substring(endQuote + 1).TrimStart();
                    return;
                }
            }

            int exeIndex = trimmed.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
            if (exeIndex > 0)
            {
                int afterExe = exeIndex + 4;
                if (afterExe == trimmed.Length || char.IsWhiteSpace(trimmed[afterExe]))
                {
                    targetPath = Environment.ExpandEnvironmentVariables(trimmed.Substring(0, afterExe));
                    arguments = trimmed.Substring(afterExe).TrimStart();
                    return;
                }
            }

            int firstSpace = trimmed.IndexOf(' ');
            if (firstSpace > 0)
            {
                targetPath = Environment.ExpandEnvironmentVariables(trimmed.Substring(0, firstSpace));
                arguments = trimmed.Substring(firstSpace + 1).TrimStart();
            }
            else
            {
                targetPath = Environment.ExpandEnvironmentVariables(trimmed);
            }
        }

        private static void ReadRegistryEntries(StartupSource source, List<StartupEntry> results)
        {
            using (RegistryKey key = OpenRunKey(source, writable: false))
            {
                if (key == null)
                    return;

                foreach (string valueName in key.GetValueNames())
                {
                    if (string.IsNullOrEmpty(valueName))
                        continue;

                    object value = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (value is string command)
                        results.Add(CreateRegistryEntry(source, valueName, command));
                }
            }
        }

        private static StartupEntry CreateRegistryEntry(StartupSource source, string name, string command)
        {
            SplitCommandLine(command, out string targetPath, out string arguments);
            byte[] approved = ReadApprovedState(source, name);

            return new StartupEntry
            {
                Source = source,
                Name = name,
                Command = command,
                TargetPath = targetPath,
                Arguments = arguments,
                RawApprovedState = approved,
                IsEnabled = IsApprovedEnabled(approved)
            };
        }

        private static void ReadFolderEntries(StartupSource source, List<StartupEntry> results)
        {
            string folder = GetFolderPath(source);
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder))
                return;

            foreach (string filePath in Directory.EnumerateFiles(folder))
            {
                string fileName = Path.GetFileName(filePath);
                if (string.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.Equals(Path.GetExtension(filePath), ".lnk", StringComparison.OrdinalIgnoreCase))
                    continue;

                ShellShortcut shortcut;
                try
                {
                    shortcut = ShellShortcut.Read(filePath);
                }
                catch
                {
                    continue;
                }

                byte[] approved = ReadApprovedState(source, fileName);
                string command = string.IsNullOrWhiteSpace(shortcut.Arguments)
                    ? $"\"{shortcut.TargetPath}\""
                    : $"\"{shortcut.TargetPath}\" {shortcut.Arguments}";

                results.Add(new StartupEntry
                {
                    Source = source,
                    Name = fileName,
                    Command = command,
                    TargetPath = shortcut.TargetPath,
                    Arguments = shortcut.Arguments,
                    RawApprovedState = approved,
                    IsEnabled = IsApprovedEnabled(approved),
                    Shortcut = shortcut
                });
            }
        }

        private static bool IsApprovedEnabled(byte[] raw)
        {
            if (raw == null || raw.Length == 0)
                return true;

            // In Windows StartupApproved, bit 0 (e.g. 0x03, 0x07) indicates disabled; even values (0x02, 0x06) indicate enabled.
            return (raw[0] & 0x01) == 0;
        }

        private static byte[] CreateEnabledBytes()
        {
            var data = new byte[12];
            data[0] = 0x02;
            return data;
        }

        private static byte[] CreateDisabledBytes(DateTime utcTime)
        {
            var data = new byte[12];
            data[0] = 0x03;
            long fileTime = utcTime.ToFileTimeUtc();
            Buffer.BlockCopy(BitConverter.GetBytes(fileTime), 0, data, 4, 8);
            return data;
        }

        private static byte[] ReadApprovedState(StartupSource source, string name)
        {
            GetApprovedLocation(source, out RegistryHive hive, out string subKey);
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            using (RegistryKey key = root.OpenSubKey(subKey, writable: false))
            {
                return key?.GetValue(name) as byte[];
            }
        }

        private static void SetApprovedState(StartupSource source, string name, byte[] data)
        {
            GetApprovedLocation(source, out RegistryHive hive, out string subKey);
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            using (RegistryKey key = root.CreateSubKey(subKey))
            {
                key.SetValue(name, data, RegistryValueKind.Binary);
            }
        }

        private static void DeleteApprovedState(StartupSource source, string name)
        {
            GetApprovedLocation(source, out RegistryHive hive, out string subKey);
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            using (RegistryKey key = root.OpenSubKey(subKey, writable: true))
            {
                key?.DeleteValue(name, throwOnMissingValue: false);
            }
        }

        private static RegistryKey OpenRunKey(StartupSource source, bool writable)
        {
            GetRunLocation(source, out RegistryHive hive, out string subKey);
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            {
                return root.OpenSubKey(subKey, writable);
            }
        }

        private static RegistryKey CreateRunKey(StartupSource source)
        {
            GetRunLocation(source, out RegistryHive hive, out string subKey);
            using (RegistryKey root = RegistryKey.OpenBaseKey(hive, RegistryView.Default))
            {
                return root.CreateSubKey(subKey);
            }
        }

        private static void GetRunLocation(StartupSource source, out RegistryHive hive, out string subKey)
        {
            switch (source)
            {
                case StartupSource.CurrentUserRun:
                    hive = RegistryHive.CurrentUser;
                    subKey = RunSubKey;
                    break;
                case StartupSource.LocalMachineRun:
                    hive = RegistryHive.LocalMachine;
                    subKey = RunSubKey;
                    break;
                case StartupSource.LocalMachineRun32:
                    hive = RegistryHive.LocalMachine;
                    subKey = Run32SubKey;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(source));
            }
        }

        private static void GetApprovedLocation(StartupSource source, out RegistryHive hive, out string subKey)
        {
            switch (source)
            {
                case StartupSource.CurrentUserRun:
                    hive = RegistryHive.CurrentUser;
                    subKey = ApprovedRunSubKey;
                    break;
                case StartupSource.LocalMachineRun:
                    hive = RegistryHive.LocalMachine;
                    subKey = ApprovedRunSubKey;
                    break;
                case StartupSource.LocalMachineRun32:
                    hive = RegistryHive.LocalMachine;
                    subKey = ApprovedRun32SubKey;
                    break;
                case StartupSource.CurrentUserFolder:
                    hive = RegistryHive.CurrentUser;
                    subKey = ApprovedFolderSubKey;
                    break;
                case StartupSource.CommonFolder:
                    hive = RegistryHive.LocalMachine;
                    subKey = ApprovedFolderSubKey;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(source));
            }
        }

        private static string GetFolderPath(StartupSource source)
        {
            switch (source)
            {
                case StartupSource.CurrentUserFolder:
                    return Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                case StartupSource.CommonFolder:
                    return Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
                default:
                    throw new ArgumentOutOfRangeException(nameof(source));
            }
        }
    }
}
