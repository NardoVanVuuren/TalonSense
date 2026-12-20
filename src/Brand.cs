// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TalonSense
{
    internal static class Brand
    {
        // One hooked blade repeated on a 120-degree pitch. Keep the open hub
        // and remove the tiny notch where it would close up on a small display.
        public static void Draw(Graphics g, float x, float y, float size)
        {
            var state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y);
            g.ScaleTransform(size / 206f, size / 206f);
            bool small = size < 32;
            using (var blade = new GraphicsPath())
            using (var facet = new GraphicsPath())
            using (var mint = new SolidBrush(Color.FromArgb(99, 237, 202)))
            using (var teal = new SolidBrush(Color.FromArgb(16, 172, 159)))
            using (var edge = new Pen(Color.FromArgb(9, 34, 43), small ? 5f : 3f))
            {
                edge.LineJoin = LineJoin.Round;
                blade.AddBezier(-33, -27, -37, -68, 4, -98, 43, -84);
                blade.AddBezier(43, -84, 67, -76, 81, -57, 81, -40);
                if (small)
                {
                    blade.AddBezier(81, -40, 64, -69, 10, -56, 1, -14);
                }
                else
                {
                    blade.AddBezier(81, -40, 75, -55, 60, -66, 44, -64);
                    blade.AddBezier(44, -64, 48, -61, 50, -59, 52, -55);
                    blade.AddBezier(52, -55, 29, -58, 6, -41, 1, -14);
                }
                blade.AddBezier(1, -14, -4, -13, -7, -11, -10, -7);
                blade.AddBezier(-10, -7, -14, -16, -23, -24, -33, -27);
                blade.CloseFigure();
                facet.AddBezier(-18, -19, -7, -25, 4, -32, 14, -42);
                facet.AddLine(14, -42, 11, -6);
                facet.AddLine(11, -6, -14, -4);
                facet.CloseFigure();

                for (int i = 0; i < 3; i++)
                {
                    g.FillPath(mint, blade);
                    var clip = g.Save();
                    g.SetClip(blade, CombineMode.Intersect);
                    g.FillPath(teal, facet);
                    g.Restore(clip);
                    g.DrawPath(edge, blade);
                    g.RotateTransform(120);
                }
            }
            g.Restore(state);
        }
    }
}
