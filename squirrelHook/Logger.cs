using Droute.Core.Discord;
using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Droute.SquirrelHook
{
    internal static class Logger
    {
        private static readonly object _lock = new object();
        private static readonly Stopwatch _clock = Stopwatch.StartNew();

        private static string _directory;
        private static string _session;

        private static int _pid;
        private static int _level = 2;

        private static Mutex _writerMutex;

        static Logger()
        {
            try
            {
                using (var process = Process.GetCurrentProcess())
                {
                    _pid = process.Id;
                    _session = process.StartTime.ToUniversalTime().ToFileTimeUtc().ToString("X", CultureInfo.InvariantCulture);
                }

                string root = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                string name = Path.GetFileName(root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));

                string branch = name.Equals("Discord", StringComparison.OrdinalIgnoreCase) ? "stable"
                    : name.Equals("DiscordCanary", StringComparison.OrdinalIgnoreCase) ? "canary"
                    : name.Equals("DiscordPTB", StringComparison.OrdinalIgnoreCase) ? "ptb" : "unknown";

                try { branch = DiscordInstallation.Open(root).Branch.ToString().ToLowerInvariant(); }
                catch (Exception ex) { System.Diagnostics.Trace.WriteLine(ex); }

                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

                if (string.IsNullOrEmpty(localAppData))
                    throw new DirectoryNotFoundException("LocalAppData is unavailable.");

                _directory = Path.Combine(localAppData, "droute", "logs", branch);

                using (var sha = SHA256.Create())
                {
                    string key = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(_directory.ToUpperInvariant()))).Replace("-", "");
                    _writerMutex = new Mutex(false, @"Global\droute.updater.log." + key);
                }

                try
                {
                    using (var registry = Registry.CurrentUser.OpenSubKey(@"Software\droute"))
                    {
                        object value = registry?.GetValue("LogLevel");
                        if (value is int && (int)value >= 0 && (int)value <= 4)
                            _level = (int)value;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.WriteLine("droute updater log settings unavailable, using INFO: " + ex);
                }

                Log(2, "INFO", $"event=updater.session.start branch={branch} root=\"{root}\" " +
                    $"version={typeof(Logger).Assembly.GetName().Version} runtime={Environment.Version} " +
                    $"architecture={(Environment.Is64BitProcess ? "x64" : "x86")} log_level={_level} " +
                    $"utc_offset_minutes={TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes}");
            }
            catch (Exception ex) { System.Diagnostics.Trace.WriteLine("droute updater logging initialization failed: " + ex); }
        }

        public static void Debug(string message)
            => Log(1, "DEBUG", message);
        public static void Info(string message)
            => Log(2, "INFO", message);
        public static void Warning(string message)
            => Log(3, "WARN", message);
        public static void Error(string message)
            => Log(4, "ERROR", message);

        private static void Log(int severity, string level, string message)
        {
            if (severity < _level)
                return;

            string record = null;
            bool acquired = false;
            try
            {
                lock (_lock)
                {
                    DateTime now = DateTime.Now;
                    string text = (message ?? "").Replace("\r", "\\r").Replace("\n", "\\n");

                    record = $"[{now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture)}] " +
                        $"[PID:{_pid}] [TID:{GetCurrentThreadId()}] [SESSION:{_session}] [UP:{_clock.ElapsedMilliseconds}] " +
                        $"[{level}] {text}{Environment.NewLine}";

                    if (_writerMutex == null || string.IsNullOrEmpty(_directory))
                        throw new InvalidOperationException("Log writer was not initialized.");

                    try { acquired = _writerMutex.WaitOne(1000); }
                    catch (AbandonedMutexException) { acquired = true; }

                    if (!acquired) throw new TimeoutException("Timed out acquiring the shared log writer.");

                    Directory.CreateDirectory(_directory);

                    string path = Path.Combine(_directory, "updater-" + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
                    byte[] bytes = Encoding.UTF8.GetBytes(record);

                    using (var stream = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete))
                    {
                        stream.Seek(0, SeekOrigin.End);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine("droute updater log write failed: " + ex);
                if (record != null) System.Diagnostics.Trace.WriteLine(record);
            }
            finally
            {
                if (acquired)
                {
                    try { _writerMutex.ReleaseMutex(); }
                    catch (Exception ex) { System.Diagnostics.Trace.WriteLine("droute updater log unlock failed: " + ex); }
                }
            }
        }

        #region [ Interop ]

        [DllImport("kernel32.dll")]
        private static extern uint GetCurrentThreadId();

        #endregion
    }
}
