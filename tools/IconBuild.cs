// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace TalonSense
{
    internal static class IconBuild
    {
        static Bitmap Render(int size)
        {
            using (var large = new Bitmap(size * 4, size * 4))
            {
                using (var g = Graphics.FromImage(large))
                {
                    g.ScaleTransform(4, 4);
                    Brand.Draw(g, size / 2f, size / 2f, size);
                }
                var bitmap = new Bitmap(size, size);
                using (var g = Graphics.FromImage(bitmap))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(large, new Rectangle(0, 0, size, size));
                }
                return bitmap;
            }
        }

        static void Main()
        {
            int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 128, 256 };
            using (var output = new BinaryWriter(File.Create("TalonSense.ico")))
            using (var images = new MemoryStream())
            {
                output.Write((short)0);
                output.Write((short)1);
                output.Write((short)sizes.Length);
                int offset = 6 + sizes.Length * 16;
                foreach (int size in sizes)
                    using (var bitmap = Render(size))
                    {
                        int before = (int)images.Length;
                        bitmap.Save(images, ImageFormat.Png);
                        output.Write((byte)size);
                        output.Write((byte)size);
                        output.Write((short)0);
                        output.Write((short)1);
                        output.Write((short)32);
                        output.Write((int)images.Length - before);
                        output.Write(offset + before);
                    }
                output.Write(images.ToArray());
            }
            using (var image = Render(512)) image.Save("talon.png", ImageFormat.Png);
        }
    }
}
