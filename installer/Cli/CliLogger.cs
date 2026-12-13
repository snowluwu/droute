using System;
using System.IO;
using Droute.Installer.Classes;

namespace Droute.Installer.Cli
{
    internal static class CliLogger
    {
        private const int LevelWidth = 5;
        private static readonly object ConsoleSync = new object();

        public static void Write(InstallationLogLevel level, string message)
        {
            ConsoleColor color;
            switch (level)
            {
                case InstallationLogLevel.Stage: color = ConsoleColor.Cyan; break;
                case InstallationLogLevel.Step: color = ConsoleColor.Gray; break;
                case InstallationLogLevel.Ok: color = ConsoleColor.Green; break;
                case InstallationLogLevel.Warn: color = ConsoleColor.Yellow; break;
                case InstallationLogLevel.Error: color = ConsoleColor.Red; break;
                default: color = ConsoleColor.Blue; break;
            }

            var writer = level == InstallationLogLevel.Error ? Console.Error : Console.Out;
            string indent = level == InstallationLogLevel.Step ? "  " : string.Empty;
            Write(level.ToString().ToUpperInvariant(), color, indent + message, writer);
        }

        private static void Write(string level, ConsoleColor color, string message, TextWriter writer)
        {
            lock (ConsoleSync)
            {
                string paddedLevel = level.PadRight(LevelWidth);
                bool redirected = ReferenceEquals(writer, Console.Error)
                    ? Console.IsErrorRedirected
                    : Console.IsOutputRedirected;

                if (redirected)
                {
                    writer.WriteLine($"[{paddedLevel}] {message}");
                    return;
                }

                ConsoleColor previousForeground = Console.ForegroundColor;
                ConsoleColor previousBackground = Console.BackgroundColor;

                try
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    writer.Write($"[{DateTime.Now:HH:mm:ss}] ");

                    Console.BackgroundColor = color;
                    Console.ForegroundColor = ConsoleColor.Black;
                    writer.Write($" {paddedLevel} ");

                    Console.BackgroundColor = previousBackground;
                    Console.ForegroundColor = color;
                    writer.Write(" ");
                    writer.WriteLine(message);
                }
                finally
                {
                    Console.ForegroundColor = previousForeground;
                    Console.BackgroundColor = previousBackground;
                }
            }
        }
    }
}
