using CommandLine;
using CommandLine.Text;
using CoreSettings = Droute.Core.Settings;
using DiscordBranch = Droute.Core.DiscordBranch;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Droute.Installer.Classes;
using Droute.Core;

namespace Droute.Installer.Cli
{
    internal static class CliRunner
    {
        private const int AttachParentProcess = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int processId);

        internal static void Run(string[] args)
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            bool attached = AttachConsole(AttachParentProcess);

            Console.ForegroundColor = ConsoleColor.Blue;
            Console.WriteLine(@"
    ____  ____  ____  __  ______________
   / __ \/ __ \/ __ \/ / / /_  __/ ____/
  / / / / /_/ / / / / / / / / / / __/
 / /_/ / _, _/ /_/ / /_/ / / / / /___
/_____/_/ |_|\____/\____/ /_/ /_____/

");

            var versionInfo = new Version(Application.ProductVersion);
            Console.ForegroundColor = ConsoleColor.DarkYellow;
            Console.WriteLine($"> CLI Mode (v. {versionInfo.Major}.{versionInfo.Minor}.{versionInfo.Build})");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("> by snowluwu <3");
            Console.WriteLine();

            using (var parser = new Parser(settings => settings.HelpWriter = null))
            {
                var result = parser.ParseArguments<CliOptions>(NormalizeCliArguments(args));
                result.WithParsed(options => CliActions(options, attached))
                    .WithNotParsed(errors => OnCliError(result, errors));
            }

            Console.ResetColor();
            Console.Out.Flush();
            Console.Error.Flush();
        }

        private static void CliActions(CliOptions opts, bool attached)
        {
            bool targetChanged = opts.Target != null || opts.Branch != null || opts.DiscordPath != null;
            bool proxyChanged = opts.Host != null || opts.Port.HasValue || opts.User != null || opts.Password != null;
            bool settingsChanged = targetChanged || proxyChanged || opts.Sunbird || opts.NoSunbird;

            bool integrationChanged = opts.DesktopShortcut || opts.NoDesktopShortcut ||
                opts.StartMenuShortcut || opts.NoStartMenuShortcut || opts.ReplaceShortcuts ||
                opts.NoReplaceShortcuts || opts.LaunchDrunOnStartup || opts.NoLaunchDrunOnStartup;

            if (integrationChanged && !opts.Install)
            {
                InvalidOptions("Integration options require --install.");
                return;
            }

            if ((opts.DesktopShortcut && opts.NoDesktopShortcut) ||
                (opts.StartMenuShortcut && opts.NoStartMenuShortcut) ||
                (opts.ReplaceShortcuts && opts.NoReplaceShortcuts) ||
                (opts.LaunchDrunOnStartup && opts.NoLaunchDrunOnStartup))
            {
                InvalidOptions("Conflicting integration options.");
                return;
            }

            if (opts.Sunbird && opts.NoSunbird)
            {
                InvalidOptions("Use either --sunbird or --no-sunbird.");
                return;
            }

            if (opts.Uninstall && (opts.Install || settingsChanged))
            {
                InvalidOptions("--uninstall must be used on its own.");
                return;
            }

            if (!opts.Install && !opts.Uninstall && !settingsChanged)
            {
                InvalidOptions("Specify an action, launch target or proxy settings.");
                return;
            }

            int targetOptions = (opts.Target != null ? 1 : 0) +
                (opts.Branch != null ? 1 : 0) + (opts.DiscordPath != null ? 1 : 0);
            if (targetOptions > 1 || (opts.DiscordPath != null && string.IsNullOrWhiteSpace(opts.DiscordPath)))
            {
                InvalidOptions("Use one of --target, --branch or a non-empty --path.");
                return;
            }

            string target = (opts.Target ?? opts.Branch)?.ToLowerInvariant();
            if (target != null && target != "stable" && target != "canary")
            {
                InvalidOptions(opts.Branch != null ? "Expected --branch stable or canary."
                    : "Expected --target stable or canary.");
                return;
            }

            try
            {
                Migration.MigrateInstaller();
                Migration.MigrateRegistry();

                if (opts.Uninstall)
                {
                    InstallationService.Uninstall(CliLogger.Write);
                    CliLogger.Write(InstallationLogLevel.Ok, "Removal completed!");
                    Environment.ExitCode = 0;
                    return;
                }

                var config = CoreSettings.Load();
                if (settingsChanged)
                {
                    ApplyOptions(config, opts, target);
                    config.Validate();
                    if (opts.DiscordPath != null)
                        Discord.Resolve(config);
                }

                if (opts.Install)
                {
                    var integration = new IntegrationOptions
                    {
                        CreateDesktopShortcut = !opts.NoDesktopShortcut,
                        CreateStartMenuShortcut = !opts.NoStartMenuShortcut,
                        ReplaceDiscordShortcuts = opts.ReplaceShortcuts,
                        LaunchDrunOnStartup = opts.LaunchDrunOnStartup
                    };
                    InstallationService.Install(config, integration, log: CliLogger.Write);
                }

                if (settingsChanged)
                {
                    config.Save();
                    if (!opts.Install)
                        CliLogger.Write(InstallationLogLevel.Ok, "Settings updated!");
                }

                if (opts.Install)
                {
                    string message = "Installation completed!";
                    if (attached && !Console.IsOutputRedirected && !Console.IsInputRedirected)
                        message += " Press Enter to return to the prompt.";
                    CliLogger.Write(InstallationLogLevel.Ok, message);
                }

                Environment.ExitCode = 0;
            }
            catch (Exception ex)
            {
                CliLogger.Write(InstallationLogLevel.Error, ex.Message);
                Environment.ExitCode = 1;
            }
        }

        private static void InvalidOptions(string message)
        {
            CliLogger.Write(InstallationLogLevel.Error, message);
            Environment.ExitCode = 2;
        }

        private static void ApplyOptions(CoreSettings config, CliOptions opts, string target)
        {
            if (opts.DiscordPath != null)
            {
                config.LaunchTarget = LaunchTarget.Custom;
                config.CustomDiscordDirectory = Path.GetFullPath(opts.DiscordPath);
            }
            else if (target != null)
            {
                config.LaunchTarget = LaunchTarget.Standard;
                config.DiscordBranch = target == "canary" ? DiscordBranch.Canary : DiscordBranch.Stable;
            }

            if (opts.Sunbird || opts.NoSunbird)
                config.UseSunbird = opts.Sunbird;

            config.Host = opts.Host ?? config.Host;
            config.Port = opts.Port ?? config.Port;
            config.User = opts.User ?? config.User;
            config.Password = opts.Password ?? config.Password;
        }

        private static void OnCliError(ParserResult<CliOptions> result, IEnumerable<Error> errors)
        {
            if (!errors.Any(error => error is VersionRequestedError))
            {
                var help = HelpText.AutoBuild(result, text =>
                {
                    text.Heading = string.Empty;
                    text.Copyright = string.Empty;
                    return HelpText.DefaultParsingErrorsHandler(result, text);
                }, example => example);

                Console.WriteLine(help);
            }

            bool helpRequested = errors.Any(error =>
                error is HelpRequestedError || error is VersionRequestedError);

            Environment.ExitCode = helpRequested ? 0 : 2;
        }

        private static string[] NormalizeCliArguments(string[] args)
        {
            var normalized = new string[args.Length];

            for (int i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], "-install", StringComparison.OrdinalIgnoreCase))
                    normalized[i] = "--install";
                else if (string.Equals(args[i], "-uninstall", StringComparison.OrdinalIgnoreCase))
                    normalized[i] = "--uninstall";
                else
                    normalized[i] = args[i];
            }

            return normalized;
        }
    }
}
