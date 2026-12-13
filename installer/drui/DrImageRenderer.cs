using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Droute.Ui
{
    internal static class DrImageRenderer
    {
        internal static void DrawCentered(Graphics graphics, Image image, Rectangle bounds)
        {
            float scale = Math.Min((float)bounds.Width / image.Width, (float)bounds.Height / image.Height);
            int width = Math.Max(1, (int)Math.Round(image.Width * scale));
            int height = Math.Max(1, (int)Math.Round(image.Height * scale));
            var destination = new Rectangle(bounds.X + (bounds.Width - width) / 2,
                bounds.Y + (bounds.Height - height) / 2, width, height);

            if (width == image.Width && height == image.Height)
            {
                graphics.DrawImageUnscaled(image, destination.Location);
                return;
            }

            var state = graphics.Save();
            try
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.PixelOffsetMode = PixelOffsetMode.Half;
                using (var attributes = new ImageAttributes())
                {
                    attributes.SetWrapMode(WrapMode.TileFlipXY);
                    graphics.DrawImage(image, destination, 0, 0, image.Width, image.Height,
                        GraphicsUnit.Pixel, attributes);
                }
            }
            finally
            {
                graphics.Restore(state);
            }
        }
    }
}
