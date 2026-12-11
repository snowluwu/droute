using System;
using System.IO;

namespace Droute.Installer.Classes
{
    internal static class CliLogger
    {
        private static readonly object ConsoleSync = new object();
        public static void Info(string message)
            => Write("INFO", ConsoleColor.Blue, message, Console.Out);

        public static void Stage(string message)
            => Write("STAGE", ConsoleColor.Magenta, message, Console.Out);

        public static void Warning(string message)
            => Write("WARN", ConsoleColor.Yellow, message, Console.Out);

        public static void Ok(string message)
            => Write("OK", ConsoleColor.Green, message, Console.Out);

        public static void Success(string message)
            => Write("SUCCESS", ConsoleColor.Green, message, Console.Out);

        public static void Error(string message)
            => Write("ERROR", ConsoleColor.Red, message, Console.Error);

        public static void Write(MessageLevel level, string message)
        {
            switch (level)
            {
                case MessageLevel.Error:
                    Error(message);
                    break;
                case MessageLevel.Warning:
                    Warning(message);
                    break;
                case MessageLevel.Success:
                    Success(message);
                    break;
                case MessageLevel.Ok:
                    Ok(message);
                    break;
                case MessageLevel.Stage:
                    Stage(message);
                    break;
                default:
                    Info(message);
                    break;
            }
        }

        private static void Write(string level, ConsoleColor color, string message, TextWriter writer)
        {
            lock (ConsoleSync)
            {
                bool redirected = ReferenceEquals(writer, Console.Error)
                    ? Console.IsErrorRedirected
                    : Console.IsOutputRedirected;

                if (redirected)
                {
                    writer.WriteLine($"[ {level} ] {message}");
                    return;
                }

                ConsoleColor previousForeground = Console.ForegroundColor;

                try
                {
                    Console.ForegroundColor = ConsoleColor.DarkGray;
                    writer.Write($"[{DateTime.Now:HH:mm:ss}] ");

                    Console.ForegroundColor = color;
                    writer.Write($"[ {level} ] ");
                    writer.WriteLine(message);
                }
                finally
                {
                    Console.ForegroundColor = previousForeground;
                }
            }
        }
    }
}
