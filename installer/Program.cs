using CommandLine;
using CommandLine.Text;
using Droute.Core.Discord;
using Droute.Installer.Classes;
using Droute.Installer.Forms;
using Droute.Installer.Properties;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;

namespace Droute.Installer
{
    internal static class Program
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool AttachConsole(int dwProcessId);

        private static bool createdNew;
        private static Mutex mtx;

        [STAThread]
        static void Main(string[] args)
        {
            mtx = new Mutex(true, "snowluwu.droute", out createdNew);

            if (!createdNew)
                return;

            if (args.Length > 0)
            {
                bool consoleAttached = AttachConsole(-1);

                #region [ banner ]

                Console.ForegroundColor = ConsoleColor.Blue;
                Console.WriteLine(@"
    ____  ____  ____  __  ______________
   / __ \/ __ \/ __ \/ / / /_  __/ ____/
  / / / / /_/ / / / / / / / / / / __/
 / /_/ / _, _/ /_/ / /_/ / / / / /___
/_____/_/ |_|\____/\____/ /_/ /_____/

");

                #endregion

                #region [ version ]

                var versionInfo = new Version(Application.ProductVersion);
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine($"> CLI Mode (v. {versionInfo.Major}.{versionInfo.Minor}.{versionInfo.Build})");

                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine("> by snowluwu <3");
                Console.WriteLine();

                #endregion

                using (var parser = new Parser(settings => settings.HelpWriter = null))
                {
                    var result = parser.ParseArguments<CliOptions>(NormalizeCliArguments(args));
                    result.WithParsed(CliActions)
                        .WithNotParsed(errors => OnCliError(result, errors));
                }

                Console.ResetColor();
                Console.Out.Flush();
                Console.Error.Flush();

                if (consoleAttached && !Console.IsOutputRedirected)
                    SendKeys.SendWait("{ENTER}");

                return;
            }

            MigrateInstallerSettings();
            var systemLanguage = Thread.CurrentThread.CurrentUICulture;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            (string Host, decimal Port, string User, string Password, bool Authentication)? proxyDraft = null;
            while (true)
            {
                string language = Settings.Default.InterfaceLanguage;
                var selectedCulture = language == "en" || language == "ru" || language == "zh-Hans"
                    ? CultureInfo.GetCultureInfo(language)
                    : null;
                CultureInfo.DefaultThreadCurrentUICulture = selectedCulture;
                Thread.CurrentThread.CurrentUICulture = selectedCulture ?? systemLanguage;

                using (var form = new MainForm { ProxyDraft = proxyDraft })
                {
                    Application.Run(form);
                    if (!form.RestartForLanguageChange)
                        break;

                    proxyDraft = form.ProxyDraft;
                }
            }
        }

        private static void MigrateInstallerSettings()
        {
            string path = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.PerUserRoamingAndLocal).FilePath;
            if (!File.Exists(path))
                return;

            var section = XDocument.Load(path).Root.Element("userSettings")?.Element(typeof(Settings).FullName);
            if (section == null)
                return;

            var settings = Settings.Default;
            bool changed = false;
            foreach (var pair in new[]
            {
                ("AutoRestartPatch", nameof(Settings.ManageDiscordDuringPatch)),
                ("AutoRestartConfig", nameof(Settings.RestartDiscordOnProxyChange)),
                ("DiscordBranch", nameof(Settings.SelectedDiscordBranch)),
                ("DiscordPath", nameof(Settings.CustomDiscordRootDirectory))
            })
            {
                var entries = section.Elements("setting");
                if (entries.Any(entry => (string)entry.Attribute("name") == pair.Item2))
                    continue;

                string oldValue = entries.FirstOrDefault(entry => (string)entry.Attribute("name") == pair.Item1)?.Element("value")?.Value;
                if (oldValue == null)
                    continue;

                if (settings.Properties[pair.Item2].PropertyType == typeof(bool))
                {
                    if (!bool.TryParse(oldValue, out bool enabled))
                        continue;

                    settings[pair.Item2] = enabled;
                }
                else
                {
                    settings[pair.Item2] = oldValue;
                }

                changed = true;
            }

            if (changed)
                settings.Save();
        }

        private static void CliActions(CliOptions opts)
        {
            if (opts.Install && opts.Uninstall)
            {
                CliLogger.WriteError("Use either `-install` or `-uninstall`, not both.");
                Environment.ExitCode = 2;
                return;
            }

            if (opts.DiscordPath != null && (opts.Branch != null || string.IsNullOrWhiteSpace(opts.DiscordPath)))
            {
                CliLogger.WriteError("Use a non-empty --path instead of --branch.");
                Environment.ExitCode = 2;
                return;
            }

            if (!Enum.TryParse(opts.Branch ?? "stable", true, out DiscordBranch branch) ||
                !Enum.IsDefined(typeof(DiscordBranch), branch))
            {
                CliLogger.WriteError("Invalid branch. Expected `stable`, `canary` or `ptb`.");
                Environment.ExitCode = 2;
                return;
            }

            try
            {
                bool configChanged = SaveOptionalSettings(opts);

                if (!opts.Install && !opts.Uninstall)
                {
                    if (!configChanged)
                    {
                        CliLogger.WriteError("No action or proxy settings were specified.");
                        Environment.ExitCode = 2;
                    }
                    else
                    {
                        Environment.ExitCode = 0;
                    }

                    return;
                }

                var installation = opts.Install && opts.DiscordPath != null ? DiscordInstallation.Open(opts.DiscordPath) : null;
                bool success = opts.Install
                    ? PatchActions.Install(branch, CliLogger.Write, installation: installation)
                    : PatchActions.Uninstall(branch, CliLogger.Write, rootDirectory: opts.DiscordPath);

                Environment.ExitCode = success ? 0 : 1;
            }
            catch (Exception ex)
            {
                CliLogger.WriteError(ex.Message);
                Environment.ExitCode = 1;
            }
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

        private static bool SaveOptionalSettings(CliOptions opts)
        {
            if (opts.Host == null && !opts.Port.HasValue && opts.User == null && opts.Password == null)
                return false;

            bool changed = false;
            var config = new ProxySettings();

            if (opts.Host != null)
            {
                config.Host = opts.Host;
                changed = true;
            }

            if (opts.Port.HasValue)
            {
                config.Port = opts.Port.Value;
                changed = true;
            }

            if (opts.User != null)
            {
                config.User = opts.User;
                changed = true;
            }

            if (opts.Password != null)
            {
                config.Password = opts.Password;
                changed = true;
            }

            if (!changed)
                return false;

            config.Save();

            CliLogger.WriteOk("Proxy configuration updated.");
            return true;
        }
    }
}
