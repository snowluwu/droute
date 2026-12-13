using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace Droute.Core
{
    /// <summary>
    /// Represents a Windows Shell shortcut (.lnk) and provides helpers to read, create, and update shortcuts.
    /// </summary>
    public sealed class ShellShortcut
    {
        public string Path { get; set; }
        public string TargetPath { get; set; } = string.Empty;
        public string Arguments { get; set; } = string.Empty;
        public string WorkingDirectory { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconLocation { get; set; } = string.Empty;
        public int WindowStyle { get; set; } = 1;
        public string Hotkey { get; set; } = string.Empty;

        public ShellShortcut() { }

        public ShellShortcut(string path)
        {
            Path = path;
        }

        /// <summary>
        /// Reads an existing shortcut file from disk.
        /// </summary>
        public static ShellShortcut Read(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("Shortcut path is required.", nameof(path));
            if (!File.Exists(path))
                throw new FileNotFoundException("Shortcut file not found.", path);

            dynamic shell = null;
            dynamic shortcut = null;
            try
            {
                shell = CreateShell();
                shortcut = shell.CreateShortcut(path);
                return new ShellShortcut(path)
                {
                    TargetPath = shortcut.TargetPath ?? string.Empty,
                    Arguments = shortcut.Arguments ?? string.Empty,
                    WorkingDirectory = shortcut.WorkingDirectory ?? string.Empty,
                    Description = shortcut.Description ?? string.Empty,
                    IconLocation = shortcut.IconLocation ?? string.Empty,
                    WindowStyle = (int)shortcut.WindowStyle,
                    Hotkey = shortcut.Hotkey ?? string.Empty
                };
            }
            finally
            {
                ReleaseCom(shortcut);
                ReleaseCom(shell);
            }
        }

        /// <summary>
        /// Creates or updates the shortcut file at <see cref="Path"/>.
        /// </summary>
        public void Save()
        {
            if (string.IsNullOrWhiteSpace(Path))
                throw new InvalidOperationException("Shortcut path is required.");

            string directory = System.IO.Path.GetDirectoryName(Path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            dynamic shell = null;
            dynamic shortcut = null;
            try
            {
                shell = CreateShell();
                shortcut = shell.CreateShortcut(Path);
                shortcut.TargetPath = TargetPath ?? string.Empty;
                shortcut.Arguments = Arguments ?? string.Empty;
                shortcut.WorkingDirectory = WorkingDirectory ?? string.Empty;
                shortcut.Description = Description ?? string.Empty;
                shortcut.IconLocation = string.IsNullOrWhiteSpace(IconLocation) ? ",0" : IconLocation;
                if (WindowStyle > 0)
                    shortcut.WindowStyle = WindowStyle;
                if (!string.IsNullOrEmpty(Hotkey))
                    shortcut.Hotkey = Hotkey;
                shortcut.Save();
            }
            finally
            {
                ReleaseCom(shortcut);
                ReleaseCom(shell);
            }
        }

        /// <summary>
        /// Enumerates .lnk files in the specified directory, skipping inaccessible subdirectories.
        /// </summary>
        public static IEnumerable<string> EnumerateShortcuts(string directory, bool recursive = false)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
                yield break;

            var pending = new Stack<string>();
            pending.Push(directory);

            while (pending.Count > 0)
            {
                string current = pending.Pop();
                string[] files;
                try
                {
                    files = Directory.GetFiles(current, "*.lnk");
                }
                catch (UnauthorizedAccessException) { continue; }
                catch (DirectoryNotFoundException) { continue; }
                catch (IOException) { continue; }

                foreach (string file in files)
                    yield return file;

                if (!recursive)
                    continue;

                try
                {
                    foreach (string sub in Directory.GetDirectories(current))
                        pending.Push(sub);
                }
                catch (UnauthorizedAccessException) { }
                catch (DirectoryNotFoundException) { }
                catch (IOException) { }
            }
        }

        /// <summary>
        /// Enumerates .lnk files in standard user locations (Desktop, Start Menu Programs, Taskbar pinned).
        /// </summary>
        public static IEnumerable<string> EnumerateUserShortcuts()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            foreach (string file in EnumerateShortcuts(desktop, recursive: false))
            {
                if (seen.Add(file))
                    yield return file;
            }

            string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            foreach (string file in EnumerateShortcuts(programs, recursive: true))
            {
                if (seen.Add(file))
                    yield return file;
            }

            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            if (!string.IsNullOrEmpty(appData))
            {
                string taskbar = System.IO.Path.Combine(
                    appData, "Microsoft", "Internet Explorer", "Quick Launch", "User Pinned", "TaskBar");
                foreach (string file in EnumerateShortcuts(taskbar, recursive: false))
                {
                    if (seen.Add(file))
                        yield return file;
                }
            }
        }

        private static dynamic CreateShell()
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell", true);
            return Activator.CreateInstance(shellType);
        }

        private static void ReleaseCom(object comObject)
        {
            if (comObject != null && Marshal.IsComObject(comObject))
                Marshal.FinalReleaseComObject(comObject);
        }
    }
}
