using Droute.Core;
using System;
using System.IO;
using System.Windows.Forms;

namespace Droute.Launcher
{
    internal static class Program
    {
        [STAThread]
        private static int Main()
        {
            try
            {
                Logger.Debug("event=launcher.resources.check");

                RestoreLibrary("weave_proxy.dll");
                RestoreLibrary("droute.dll");

                var settings = Settings.Load();

                Logger.Info($"event=launcher.target target={settings.LaunchTarget} sunbird={settings.UseSunbird}");
                var discord = Discord.Resolve(settings);
                if (settings.FixElectronFallback)
                    ResetFailedStarts(discord);

                return Startup.Run(discord, settings.UseSunbird);
            }
            catch (Exception ex)
            {
                Logger.Error($"event=launcher.failed exception={ex}");
                MessageBox.Show(ex.Message, "Discord Droute", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static void ResetFailedStarts(Discord discord)
        {
            try
            {
                int attempts = discord.ResetFailedStarts();
                if (attempts > 0)
                    Logger.Info($"event=phoenix.boot_state.reset attempts={attempts}");
            }
            catch (Exception ex)
            {
                // A failed repair should never block a normal Discord launch.
                Logger.Warning($"event=phoenix.boot_state.failed exception={ex.Message}");
            }
        }

        internal static string GetModulePath(string name)
        {
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
        }

        private static void RestoreLibrary(string name)
        {
            string path = GetModulePath(name);

            if (File.Exists(path))
            {
                Logger.Debug($"event=launcher.module.present path=\"{path}\"");
                return;
            }

            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            try
            {
                using (var source = typeof(Program).Assembly.GetManifestResourceStream(name))
                {
                    if (source == null || source.Length == 0)
                        throw new InvalidDataException($"Missing embedded library: {name}");

                    using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                        source.CopyTo(output);
                }

                try
                {
                    File.Move(temporary, path);
                    Logger.Info($"event=launcher.module.restored path=\"{path}\"");
                }
                catch (IOException) when (File.Exists(path))
                {
                    Logger.Debug($"event=launcher.module.present path=\"{path}\"");
                }
            }
            finally { File.Delete(temporary); }
        }
    }
}
