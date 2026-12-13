using System.Drawing;

namespace Droute.Ui
{
    public static class DrPalette
    {
        public const string Window = "#191A1D";
        public const string Sidebar = "#202126";
        public const string Content = "#292B30";
        public const string Card = "#34363D";
        public const string Outline = "#898E9B";
        public const string Text = "#F2F3F5";
        public const string MutedText = "#C4C8D1";
        public const string Accent = "#AAB2FF";

        public static Color ColorOf(string hex) => ColorTranslator.FromHtml(hex);
    }
}
