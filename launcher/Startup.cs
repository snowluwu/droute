using Droute.Core;
using Droute.Launcher.Classes;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Droute.Launcher
{
    internal static class Startup
    {
        internal static int Run(Discord discord, bool useSunbird)
        {
            string executablePath = discord.ExecutablePath;
            var modules = BuildModules(useSunbird);

            Logger.Info($"event=launcher.executable.resolved branch={discord.Branch} path=\"{executablePath}\" modules={modules.Count}");

            var startInfo = new ProcessStartInfo(executablePath)
            {
                WorkingDirectory = Path.GetDirectoryName(executablePath)
            };

            using (PhoenixLauncher.Start(startInfo, modules)) { }
            return 0;
        }

        private static List<string> BuildModules(bool useSunbird)
        {
            var modules = new List<string>
            {
                Program.GetModulePath("weave_proxy.dll"),
                Program.GetModulePath("droute.dll")
            };

            if (useSunbird)
            {
                if (File.Exists(Installation.SunbirdPath))
                    modules.Add(Installation.SunbirdPath);
                else
                    Logger.Warning("event=launcher.sunbird.skipped reason=module_not_found");
            }

            return modules;
        }
    }
}
