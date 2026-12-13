using Droute.Installer.Classes;
using Droute.Installer.Cli;
using Droute.Installer.Forms;
using Droute.Installer.Properties;
using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;

namespace Droute.Installer
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            using (var mutex = new Mutex(true, "snowluwu.droute", out bool createdNew))
            {
                if (!createdNew)
                    return;

                if (args.Length > 0)
                    CliRunner.Run(args);
                else
                    RunGui();
            }
        }

        private static void RunGui()
        {
            Migration.MigrateInstaller();
            Migration.MigrateRegistry();

            string language = Settings.Default.InterfaceLanguage;
            if (language == "en" || language == "ru" || language == "zh-Hans")
            {
                var culture = CultureInfo.GetCultureInfo(language);
                CultureInfo.DefaultThreadCurrentUICulture = culture;
                Thread.CurrentThread.CurrentUICulture = culture;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using (var form = new MainForm())
                Application.Run(form);
        }
    }
}
