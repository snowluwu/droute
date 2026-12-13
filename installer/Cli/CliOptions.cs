using CommandLine;

namespace Droute.Installer.Cli
{
    public class CliOptions
    {
        [Option('i', "install", Required = false, HelpText = "Install or update the shared Droute files.")]
        public bool Install { get; set; }

        [Option('u', "uninstall", Required = false, HelpText = "Remove the shared Droute files.")]
        public bool Uninstall { get; set; }

        [Option("desktop-shortcut", HelpText = "Enable the desktop shortcut.")]
        public bool DesktopShortcut { get; set; }

        [Option("no-desktop-shortcut", HelpText = "Disable the desktop shortcut.")]
        public bool NoDesktopShortcut { get; set; }

        [Option("start-menu-shortcut", HelpText = "Enable the Start menu shortcut.")]
        public bool StartMenuShortcut { get; set; }

        [Option("no-start-menu-shortcut", HelpText = "Disable the Start menu shortcut.")]
        public bool NoStartMenuShortcut { get; set; }

        [Option("replace-shortcuts", HelpText = "Open the selected Discord client through Droute from existing shortcuts.")]
        public bool ReplaceShortcuts { get; set; }

        [Option("no-replace-shortcuts", HelpText = "Restore Discord shortcuts previously replaced by Droute.")]
        public bool NoReplaceShortcuts { get; set; }

        [Option("launcher-autorun", HelpText = "Start the selected Discord client through Droute at Windows sign-in.")]
        public bool LaunchDrunOnStartup { get; set; }

        [Option("no-launcher-autorun", HelpText = "Remove Droute from Windows startup and restore the saved entries.")]
        public bool NoLaunchDrunOnStartup { get; set; }

        [Option("target", HelpText = "Launch target: stable or canary.")]
        public string Target { get; set; }

        [Option("sunbird", HelpText = "Enable Sunbird for the selected Discord client.")]
        public bool Sunbird { get; set; }

        [Option("no-sunbird", HelpText = "Disable Sunbird.")]
        public bool NoSunbird { get; set; }

        [Option("branch", Required = false, HelpText = "Compatibility alias for --target stable or canary.")]
        public string Branch { get; set; }

        [Option("path", Required = false, HelpText = "Select the Discord root folder.")]
        public string DiscordPath { get; set; }

        [Option("host", Required = false, HelpText = "Proxy address.")]
        public string Host { get; set; }

        [Option("port", Required = false, HelpText = "Proxy port.")]
        public int? Port { get; set; }

        [Option("user", Required = false, HelpText = "Proxy user.")]
        public string User { get; set; }

        [Option("password", Required = false, HelpText = "Proxy password.")]
        public string Password { get; set; }
    }
}
