// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
namespace TalonSense
{
    static class Preview
    {
        // Timeline over the actual test window captures, at 150% desktop scaling.
        static double[] at = { 0, 1.1, 3.4, 5.3, 7.3, 8.25, 8.9, 10.5, 12.6, 14.6, 15.8, 17.8, 19.5 };
        static string[] captures = { "",         "normal-150", "performance", "boost", "step1",
                                     "step2",    "adjust",     "applied",     "max",   "auto",
                                     "restored", "",           "restored" };
        static string[] title = { "Open from the tray",  "Check temperatures", "Switch power modes",
                                  "Adjust each fan",     "Set the boost",      "Watch the RPM",
                                  "Use maximum cooling", "Return to Auto",     "Hide to the tray",
                                  "Open it again" };
        static string[] line1 = { "Click the TalonSense icon.",        "CPU and GPU readings refresh",
                                  "Select a profile. The highlight",   "Open Boost to adjust how much",
                                  "Use the minus and plus buttons",    "The readings show what the fans",
                                  "Max asks the firmware to run both", "Auto gives control back to the",
                                  "Closing the panel pauses sensor",   "Right-click the tray icon and" };
        static string[] line2 = { "",
                                  "while the panel is open.",
                                  "follows the firmware response.",
                                  "extra cooling to request.",
                                  "and choose Apply.",
                                  "are actually doing.",
                                  "fans at full speed.",
                                  "laptop. Then select Balanced.",
                                  "checks until you reopen it.",
                                  "choose Quit to exit completely." };
        static int[] tx = { 1110, 992, 921, 890, 754, 754, 1110, 1112, 728, 848, 1185, 1110, 910 };
        static int[] ty = { 775, 524, 636, 525, 585, 585, 591, 636, 636, 524, 271, 775, 707 };
        static int[] captions = { 0, 1, 2, 3, 4, 4, 4, 5, 6, 7, 7, 8, 9 };
        const int Width = 1280, Height = 800, Frames = 22 * 24;
        static void Main(string[] args)
        {
            var images = new Bitmap[at.Length];
            for (int i = 0; i < images.Length; i++)
                if (captures[i] != "")
                    images[i] = new Bitmap("evidence/" + captures[i] + ".png");
            var start = new ProcessStartInfo(
                args[0],
                "-hide_banner -loglevel error -y -f rawvideo -pix_fmt bgra -s 1280x800 -r 24 -i pipe:0 -an -c:v libx264 -crf 16 -preset veryfast -pix_fmt yuv420p -movflags +faststart evidence/TalonSense.mp4");
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            start.RedirectStandardInput = true;
            var proc = Process.Start(start);
            byte[] bytes = new byte[Width * Height * 4];
            using (var stream = proc.StandardInput.BaseStream)
            using (var frame = new Bitmap(Width, Height, PixelFormat.Format32bppArgb))
            {
                for (int f = 0; f < Frames; f++)
                {
                    double time = f / 24.0;
                    int i = 0;
                    while (i < at.Length - 1 && time >= at[i + 1])
                        i++;
                    using (var g = Graphics.FromImage(frame))
                    {
                        Skin.Prep(g);
                        using (var grad = new LinearGradientBrush(
                                   new Point(0, 0), new Point(1280, 800), Color.FromArgb(12, 19, 25),
                                   Color.FromArgb(29, 58, 69))) g.FillRectangle(grad, 0, 0, Width, Height);
                        Brand.Draw(g, 80, 101, 48);
                        Skin.Label(g, "TalonSense", 111, 79, 360, 42, 26, Skin.Bright, true);
                        Skin.Label(g, "WINDOWS TRAY    /    DEMO", 59, 137, 490, 30, 15, Skin.Muted, true);
                        Skin.Label(g, title[captions[i]], 55, 306, 521, 66, 38, Skin.Bright, true);
                        Skin.Label(g, line1[captions[i]], 58, 391, 510, 36, 22, Skin.Muted);
                        Skin.Label(g, line2[captions[i]], 58, 428, 510, 36, 22, Skin.Muted);
                        Skin.Label(g, "Simulated readings", 59, 662, 460, 38, 17, Skin.Muted);
                        Skin.Box(g, Skin.Line, 62, 714, 440, 4, 2);
                        Skin.Box(g, Skin.Mint, 62, 714, Math.Max(4, 440 * f / Frames), 4, 2);
                        using (var b = new SolidBrush(Color.FromArgb(20, 27, 35)))
                            g.FillRectangle(b, 0, 750, 1280, 50);
                        Brand.Draw(g, 1110, 775, 27);
                        Skin.Label(g, "12:45 AM", 1155, 755, 112, 36, 17, Skin.Bright);
                        if (images[i] != null)
                        {
                            var img = images[i];
                            int y = 735 - img.Height;
                            Skin.Box(g, Color.FromArgb(80, 0, 0, 0), 610, y + 5, img.Width, img.Height, 16);
                            using (var r = Skin.Path(610, y, img.Width, img.Height, 14))
                            {
                                g.SetClip(r);
                                g.DrawImageUnscaled(img, 610, y);
                                g.ResetClip();
                            }
                        }
                        if (i != at.Length - 1)
                        {
                            int old = Math.Max(0, i - 1);
                            double t = Math.Min(1, (time - at[i]) / 0.66);
                            t = t * t * (3 - 2 * t);
                            float x = (float)(tx[old] + (tx[i] - tx[old]) * t),
                                  y = (float)(ty[old] + (ty[i] - ty[old]) * t);
                            // Keep each pointer target aligned with the captured button.
                            double left = at[i + 1] - time;
                            if (left < 0.34)
                                using (var p = new Pen(Skin.Mint, 3))
                                    g.DrawEllipse(p, x - 19, y - 19, 38, 38);
                            var points = new[] { new PointF(x, y),           new PointF(x + 1, y + 24),
                                                 new PointF(x + 7, y + 18),  new PointF(x + 12, y + 28),
                                                 new PointF(x + 17, y + 25), new PointF(x + 12, y + 15),
                                                 new PointF(x + 21, y + 14) };
                            g.FillPolygon(Brushes.White, points);
                            using (var p = new Pen(Color.Black, 1.5f)) g.DrawPolygon(p, points);
                        }
                    }
                    var data = frame.LockBits(new Rectangle(0, 0, Width, Height), ImageLockMode.ReadOnly,
                                              PixelFormat.Format32bppArgb);
                    Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                    frame.UnlockBits(data);
                    stream.Write(bytes, 0, bytes.Length);
                }
            }
            proc.WaitForExit();
            if (proc.ExitCode != 0)
                throw new Exception("Video encoding failed.");
            foreach (var img in images)
                if (img != null)
                    img.Dispose();
        }
    }
}
