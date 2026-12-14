namespace Droute.Installer.Classes
{
    internal sealed class IntegrationOptions
    {
        public bool CreateDesktopShortcut { get; set; } = true;

        public bool CreateStartMenuShortcut { get; set; } = true;

        public bool ReplaceDiscordShortcuts { get; set; }

        public bool LaunchDrunOnStartup { get; set; }

        public static IntegrationOptions FromPreferences()
        {
            var preferences = Properties.Settings.Default;
            return new IntegrationOptions
            {
                CreateDesktopShortcut = !preferences.ReplaceDiscordShortcuts,
                CreateStartMenuShortcut = !preferences.ReplaceDiscordShortcuts,
                ReplaceDiscordShortcuts = preferences.ReplaceDiscordShortcuts,
                LaunchDrunOnStartup = preferences.LaunchDrunOnStartup
            };
        }
    }
}
