using CommandLine;

namespace Droute.Installer.Classes
{
    internal class CliOptions
    {
        [Option('i', "install", Required = false, HelpText = "Install Droute.")]
        public bool Install { get; set; }

        [Option('u', "uninstall", Required = false, HelpText = "Remove Droute.")]
        public bool Uninstall { get; set; }

        [Option("branch", Required = false, HelpText = "Discord branch: stable (default), canary or ptb.")]
        public string Branch { get; set; }

        [Option("path", Required = false, HelpText = "Custom Discord root directory containing app-* folders. Use instead of --branch.")]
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
