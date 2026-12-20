// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace TalonSense
{
    internal static class Skin
    {
        public static Color Base = Color.FromArgb(20, 24, 30), Panel = Color.FromArgb(31, 37, 45),
                            Line = Color.FromArgb(47, 55, 65), Bright = Color.FromArgb(241, 245, 249),
                            Muted = Color.FromArgb(172, 185, 199), Mint = Color.FromArgb(115, 233, 195),
                            Blue = Color.FromArgb(134, 192, 255), Warm = Color.FromArgb(255, 188, 102),
                            Ink = Color.FromArgb(12, 42, 36);
        public static GraphicsPath Path(float x, float y, float w, float h, float r)
        {
            var p = new GraphicsPath();
            float d = 2 * r;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }
        public static void Box(Graphics g, Color c, float x, float y, float w, float h, float r)
        {
            using (var p = Path(x, y, w, h, r))
            using (var b = new SolidBrush(c))
                g.FillPath(b, p);
        }
        public static void Fan(Graphics g, Color c, float centerX, float centerY, float size)
        {
            var save = g.Save();
            g.TranslateTransform(centerX, centerY);
            g.ScaleTransform(size / 32f, size / 32f);
            using (var b = new SolidBrush(c))
            using (var blade = new GraphicsPath())
            {
                blade.AddBezier(-2, -4, -12, -9, -3, -18, 6, -14);
                blade.AddBezier(6, -14, 3, -12, 6, -7, 2, -4);
                blade.CloseFigure();
                for (int i = 0; i < 5; i++)
                {
                    g.FillPath(b, blade);
                    g.RotateTransform(72);
                }
                g.FillEllipse(b, -2.8f, -2.8f, 5.6f, 5.6f);
            }
            g.Restore(save);
        }
        public static void Label(Graphics g, string s, float x, float y, float width, float height,
                                 float size, Color color, bool bold = false,
                                 StringAlignment align = StringAlignment.Near)
        {
            using (var f = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", size, FontStyle.Regular, GraphicsUnit.Pixel))
            using (var b = new SolidBrush(color))
            using (var format = new StringFormat(StringFormatFlags.NoWrap))
            {
                format.Alignment = align;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                g.DrawString(s, f, b, new RectangleF(x, y, width, height), format);
            }
        }
        public static void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        }
    }
    internal sealed class Key : Button
    {
        internal bool Selected = false, Plain = false;
        internal float ScaleFactor = 1f;
        bool over, down;
        internal Key(string name)
        {
            Text = name;
            AccessibleName = name;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer,
                     true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseMnemonic = false;
            BackColor = Skin.Base;
            ForeColor = Skin.Bright;
            Cursor = Cursors.Hand;
        }
        protected override void OnMouseEnter(EventArgs e)
        {
            over = true;
            Invalidate();
            base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            over = false;
            down = false;
            Invalidate();
            base.OnMouseLeave(e);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            down = true;
            Invalidate();
            base.OnMouseDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            down = false;
            Invalidate();
            base.OnMouseUp(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Skin.Prep(g);
            g.Clear(Skin.Base);
            Color bg = Selected ? Skin.Mint : Plain ? Skin.Base : Skin.Panel;
            if (over && Enabled)
                bg = Selected ? Color.FromArgb(146, 247, 213) : Color.FromArgb(51, 61, 73);
            if (down && Enabled)
                bg = Selected ? Color.FromArgb(88, 207, 172) : Color.FromArgb(63, 76, 90);
            Color fg = Selected ? Skin.Ink : Plain ? Skin.Muted : Skin.Bright;
            if (!Enabled && !Selected)
                fg = Color.FromArgb(113, 126, 139);
            g.ScaleTransform(ScaleFactor, ScaleFactor);
            float w = Width / ScaleFactor, h = Height / ScaleFactor;
            Skin.Box(g, bg, 0, 0, w, h, 7);
            if (Name == "hide")
            {
                using (var pen = new Pen(fg, 1.5f))
                {
                    g.DrawLine(pen, w / 2 - 5, h / 2 - 5, w / 2 + 5, h / 2 + 5);
                    g.DrawLine(pen, w / 2 + 5, h / 2 - 5, w / 2 - 5, h / 2 + 5);
                }
            }
            else
            {
                Skin.Label(g, Text, 0, -1, w, h, Text.Length > 9 ? 12.5f : 13.5f, fg, true,
                           StringAlignment.Center);
            }
            if (Focused && ShowFocusCues)
                using (var p = Skin.Path(3, 3, w - 6, h - 6, 5))
                using (var pen = new Pen(fg, 1))
                {
                    pen.DashStyle = DashStyle.Dot;
                    g.DrawPath(pen, p);
                }
        }
    }
}
