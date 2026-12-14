using Microsoft.Win32;
using System;
using System.IO;

namespace Droute.Core
{
    public sealed class Settings
    {
        public const string RegistryPath = @"Software\droute";

        public string Host { get; set; } = "127.0.0.1";
        public int Port { get; set; } = 1080;

        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public int ConnectTimeout { get; set; } = 5000;
        public int ReconnectInterval { get; set; } = 3000;

        public LogLevel LogLevel { get; set; } = LogLevel.Info;

        public bool FixElectronFallback { get; set; } = true;
        public bool UseSunbird { get; set; }
        public LaunchTarget LaunchTarget { get; set; } = LaunchTarget.Standard;
        public DiscordBranch DiscordBranch { get; set; } = DiscordBranch.Stable;
        public string CustomDiscordDirectory { get; set; } = string.Empty;

        /// <summary>
        /// Reads a snapshot without writing to the registry. Missing values use defaults.
        /// </summary>
        public static Settings Load()
        {
            var settings = new Settings();
            using (var root = Registry.CurrentUser.OpenSubKey(RegistryPath))
            using (var proxy = root?.OpenSubKey("proxy"))
            using (var launcher = root?.OpenSubKey("launcher"))
            {
                settings.LogLevel = (LogLevel)Read(root, nameof(LogLevel), (int)settings.LogLevel);

                settings.Host = Read(proxy, nameof(Host), settings.Host);
                settings.Port = Read(proxy, nameof(Port), settings.Port);

                settings.User = Read(proxy, nameof(User), settings.User);
                settings.Password = Read(proxy, nameof(Password), settings.Password);

                settings.ConnectTimeout = Read(proxy, nameof(ConnectTimeout), settings.ConnectTimeout);
                settings.ReconnectInterval = Read(proxy, nameof(ReconnectInterval), settings.ReconnectInterval);

                settings.FixElectronFallback = ReadFlag(launcher, nameof(FixElectronFallback), settings.FixElectronFallback);
                settings.UseSunbird = ReadFlag(launcher, nameof(UseSunbird), settings.UseSunbird);

                int target = Read(launcher, nameof(LaunchTarget), (int)settings.LaunchTarget);
                if (Enum.IsDefined(typeof(LaunchTarget), target))
                    settings.LaunchTarget = (LaunchTarget)target;
                settings.DiscordBranch = (DiscordBranch)Read(launcher, nameof(DiscordBranch), (int)settings.DiscordBranch);
                settings.CustomDiscordDirectory = Read(launcher, nameof(CustomDiscordDirectory), settings.CustomDiscordDirectory);
            }
            return settings;
        }

        private static bool ReadFlag(RegistryKey key, string name, bool fallback)
            => Read(key, name, fallback ? 1 : 0) != 0;

        private static T Read<T>(RegistryKey key, string name, T fallback)
        {
            object value = key?.GetValue(name);
            if (value == null)
                return fallback;
            if (value is T result)
                return result;

            throw new InvalidDataException($"Invalid registry type for {name}.");
        }

        /// <summary>
        /// Validates and saves the snapshot for the current user.
        /// </summary>
        public void Save()
        {
            Validate();
            using (var root = Registry.CurrentUser.CreateSubKey(RegistryPath))
            using (var proxy = root.CreateSubKey("proxy"))
            using (var launcher = root.CreateSubKey("launcher"))
            {
                WriteProxy(root, proxy);
                launcher.SetValue(nameof(UseSunbird), UseSunbird ? 1 : 0);
                launcher.SetValue(nameof(FixElectronFallback), FixElectronFallback ? 1 : 0);
                WriteLaunchTarget(launcher);
            }
        }

        public void SaveSunbird(bool enabled)
            => UseSunbird = SaveLauncherFlag(nameof(UseSunbird), enabled);

        public void SaveFixElectronFallback(bool enabled)
            => FixElectronFallback = SaveLauncherFlag(nameof(FixElectronFallback), enabled);

        private static bool SaveLauncherFlag(string name, bool enabled)
        {
            using (var launcher = Registry.CurrentUser.CreateSubKey(RegistryPath + @"\launcher"))
                launcher.SetValue(name, enabled ? 1 : 0);

            return enabled;
        }

        public void SaveLaunchTarget()
        {
            ValidateLaunchTarget();
            using (var launcher = Registry.CurrentUser.CreateSubKey(RegistryPath + @"\launcher"))
                WriteLaunchTarget(launcher);
        }

        private void WriteLaunchTarget(RegistryKey launcher)
        {
            launcher.SetValue(nameof(DiscordBranch), (int)DiscordBranch, RegistryValueKind.DWord);
            launcher.SetValue(nameof(CustomDiscordDirectory), CustomDiscordDirectory ?? string.Empty, RegistryValueKind.String);
            launcher.SetValue(nameof(LaunchTarget), (int)LaunchTarget, RegistryValueKind.DWord);
        }

        /// <summary>
        /// Resets proxy and logging settings while preserving launcher preferences.
        /// </summary>
        public static void ResetProxy()
        {
            using (var root = Registry.CurrentUser.CreateSubKey(RegistryPath))
            using (var proxy = root.CreateSubKey("proxy"))
                new Settings().WriteProxy(root, proxy);
        }

        public void SaveProxy()
        {
            ValidateProxyServer();
            using (var proxy = Registry.CurrentUser.CreateSubKey(RegistryPath + @"\proxy"))
                WriteProxyServer(proxy);
        }

        private void WriteProxy(RegistryKey root, RegistryKey proxy)
        {
            root.SetValue(nameof(LogLevel), (int)LogLevel, RegistryValueKind.DWord);
            WriteProxyServer(proxy);
            proxy.SetValue(nameof(ConnectTimeout), ConnectTimeout, RegistryValueKind.DWord);
            proxy.SetValue(nameof(ReconnectInterval), ReconnectInterval, RegistryValueKind.DWord);
        }

        private void WriteProxyServer(RegistryKey proxy)
        {
            proxy.SetValue(nameof(Host), Host.Trim(), RegistryValueKind.String);
            proxy.SetValue(nameof(Port), Port, RegistryValueKind.DWord);

            proxy.SetValue(nameof(User), User ?? string.Empty, RegistryValueKind.String);
            proxy.SetValue(nameof(Password), Password ?? string.Empty, RegistryValueKind.String);
        }

        /// <summary>
        /// Checks values without requiring Discord to be installed.
        /// </summary>
        /// <exception cref="ArgumentException">A setting is invalid.</exception>
        public void Validate()
        {
            ValidateProxyServer();
            ValidateLaunchTarget();

            if (ConnectTimeout < 100)
                throw new ArgumentOutOfRangeException(nameof(ConnectTimeout), "Connection timeout must be at least 100 ms.");

            if (ReconnectInterval < 100)
                throw new ArgumentOutOfRangeException(nameof(ReconnectInterval), "Reconnect interval must be at least 100 ms.");

            if (!Enum.IsDefined(typeof(LogLevel), LogLevel))
                throw new ArgumentOutOfRangeException(nameof(LogLevel));
        }

        private void ValidateProxyServer()
        {
            if (string.IsNullOrWhiteSpace(Host))
                throw new ArgumentException("Proxy host must not be empty.", nameof(Host));

            if (Port < 1 || Port > 65535)
                throw new ArgumentOutOfRangeException(nameof(Port), "Proxy port must be between 1 and 65535.");
        }

        private void ValidateLaunchTarget()
        {
            if (!Enum.IsDefined(typeof(LaunchTarget), LaunchTarget))
                throw new ArgumentOutOfRangeException(nameof(LaunchTarget));

            if (DiscordBranch != DiscordBranch.Stable && DiscordBranch != DiscordBranch.Canary)
                throw new ArgumentOutOfRangeException(nameof(DiscordBranch), "Expected Stable or Canary.");

            if (LaunchTarget == LaunchTarget.Custom && string.IsNullOrWhiteSpace(CustomDiscordDirectory))
                throw new ArgumentException("Custom Discord directory is required.", nameof(CustomDiscordDirectory));
        }
    }
}
