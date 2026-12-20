// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace TalonSense
{
    internal sealed partial class Flyout : Form
    {
        const int W = 416, H = 336, Extra = 126;
        readonly Key[] power = new Key[4], fans = new Key[3];
        static readonly Mode[] modes = { Mode.Quiet, Mode.Balanced, Mode.Performance, Mode.Turbo };
        readonly Key hide, apply, cancel;
        readonly Key[] steps = new Key[4];
        readonly ToolTip tips = new ToolTip();
        int cpu = 55, gpu = 65;
        bool expanded;
        internal float factor = 1;
        internal State current;
        internal string message = "";
        internal bool warning, busy, hidePending, exitPending, autoPending, quitting;
        readonly Control control;
        readonly Timer timer = new Timer { Interval = 2500 };
        internal NotifyIcon icon;
        ContextMenuStrip menu;
        readonly Dictionary<Key, Rectangle> positions = new Dictionary<Key, Rectangle>();

        [DllImport("user32.dll")]
        static extern uint GetDpiForWindow(IntPtr w);
        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr w, int key, ref int value, int length);

        internal Flyout(Control main)
        {
            control = main;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Skin.Base;
            ForeColor = Skin.Bright;
            DoubleBuffered = true;
            Text = "TalonSense";
            AccessibleName = "TalonSense fan and power controls";
            KeyPreview = true;
            hide = Add("Hide to tray", 368, 11, 32, 32, delegate { HidePanel(); });
            hide.Name = "hide";
            hide.Plain = true;
            tips.SetToolTip(hide, "Hide to the notification area (Esc)");
            for (int i = 0; i < 4; i++)
            {
                int j = i;
                power[i] = Add(modes[i].ToString(), 18 + 96 * i, 177, 90, 36, delegate {
                    var target = ModeChoice(j);
                    Expand(false);
                    Execute(delegate { control.Power(target); }, "Switching to " + target + "…");
                });
            }
            fans[0] = Add("Auto", 18, 252, 122, 36, delegate { SetAuto(); });
            fans[1] = Add("Boost", 146, 252, 122, 36, delegate { Expand(!expanded); });
            fans[2] = Add("Max", 274, 252, 122, 36, delegate {
                Expand(false);
                Execute(delegate { control.Fans(Cooling.Max); }, "Checking both fans…");
            });
            tips.SetToolTip(fans[0], "Return both fans to firmware control");
            tips.SetToolTip(fans[1], "Adjust extra cooling for each fan");
            tips.SetToolTip(fans[2], "Ask the firmware for maximum cooling");
            for (int i = 0; i < 4; i++)
            {
                int j = i;
                steps[i] =
                    Add(i % 2 == 0 ? "−" : "+", i % 2 == 0 ? 80 : 171, 306 + (i / 2) * 40, 32, 32, delegate {
                        int d = j % 2 == 0 ? -5 : 5;
                        if (j < 2)
                            cpu = Limit(cpu + d);
                        else
                            gpu = Limit(gpu + d);
                        UpdateKeys();
                        Invalidate();
                    });
                steps[i].AccessibleName =
                    (i % 2 == 0 ? "Decrease " : "Increase ") + (i < 2 ? "CPU" : "GPU") + " boost";
            }
            apply = Add("Apply", 269, 350, 129, 32, delegate {
                int c = cpu, g = gpu;
                Execute(delegate { control.Fans(Cooling.Boost, c, g); }, "Checking both fans…");
            });
            apply.Selected = true;
            cancel = Add("Cancel", 269, 310, 129, 32, delegate { Expand(false); });
            timer.Tick += delegate
            {
                if (Visible && !busy)
                    Execute(null, null);
            };
            EnableLayout(1);
            UpdateKeys();
        }
        static int Limit(int x) { return Math.Min(95, Math.Max(25, x)); }
        Mode ModeChoice(int j)
        {
            return j == 0 && current != null && current.Supply.Known && !current.Supply.Ac
                ? Mode.Eco : modes[j];
        }
        Key Add(string title, int x, int y, int w, int h, Action clicked)
        {
            var k = new Key(title);
            k.Click += delegate { clicked(); };
            positions.Add(k, new Rectangle(x, y, w, h));
            Controls.Add(k);
            return k;
        }
        int D(float x) { return (int)Math.Round(x * factor); }
        internal void EnableLayout(float scale)
        {
            factor = scale;
            SuspendLayout();
            ClientSize = new Size(D(W), D(H + (expanded ? Extra : 0)));
            foreach (var pair in positions)
            {
                var r = pair.Value;
                pair.Key.ScaleFactor = scale;
                pair.Key.SetBounds(D(r.X), D(r.Y), D(r.Right) - D(r.X), D(r.Bottom) - D(r.Y));
                pair.Key.Visible = r.Y < H - 36 || expanded;
            }
            ResumeLayout();
            Invalidate(true);
        }
        internal void Expand(bool open)
        {
            if (open && current != null && current.Fans == Cooling.Boost)
            {
                cpu = Limit(current.BoostCpu);
                gpu = Limit(current.BoostGpu);
            }
            expanded = open;
            EnableLayout(factor);
            if (Visible)
                PositionPanel();
            UpdateKeys();
        }
        internal void UpdateKeys()
        {
            bool data = current != null;
            for (int i = 0; i < 4; i++)
            {
                var choice = ModeChoice(i);
                var key = power[i];
                key.Text = choice.ToString();
                key.Selected = data && current.Profile == choice;
                key.Enabled = data && !busy && Control.CanSelect(choice, current.Supply);
                key.AccessibleName = key.Text + (key.Selected ? " selected" : "");
                key.Invalidate();
            }
            for (int i = 0; i < 3; i++)
            {
                var key = fans[i];
                var target = i == 0 ? Cooling.Auto : i == 1 ? Cooling.Boost : Cooling.Max;
                key.Selected = data && current.Fans == target;
                key.Enabled = !busy && (i == 0 || (data && current.Supply.Ready));
                key.AccessibleName = key.Text + (key.Selected ? " selected" : "");
                key.Invalidate();
            }
            cancel.Enabled = !busy;
            apply.Enabled = !busy && data && current.Supply.Ready;
            for (int i = 0; i < 4; i++)
            {
                int val = i < 2 ? cpu : gpu;
                steps[i].Enabled = !busy && (i % 2 == 0 ? val > 25 : val < 95);
                steps[i].AccessibleDescription = val + " percent";
            }
            AccessibleDescription = data ? current.ToString() : message;
            Invalidate();
        }
        void Reading(Graphics g, int x, string name, int temp, int rpm, Color color)
        {
            Skin.Box(g, Skin.Panel, x, 55, 185, 84, 10);
            Skin.Label(g, name, x + 12, 61, 54, 21, 12, Skin.Muted, true);
            string t = temp <= 0 ? "—" : temp + "°C";
            Skin.Label(g, t, x + 10, 79, 104, 39, 28, temp >= 90 ? Skin.Warm : Skin.Bright, true);
            Skin.Fan(g, color, x + 106, 92, 16);
            Skin.Label(g,
                       rpm < 0 ? "—" : rpm.ToString("N0", System.Globalization.CultureInfo.InvariantCulture),
                       x + 114, 78, 60, 23, 15, Skin.Bright, true, StringAlignment.Far);
            Skin.Label(g, "RPM", x + 114, 99, 60, 15, 10.5f, Skin.Muted, true, StringAlignment.Far);
            Skin.Box(g, Skin.Line, x + 14, 122, 157, 4, 2);
            if (temp > 0)
                Skin.Box(g, temp >= 90 ? Skin.Warm : color, x + 14, 122,
                         Math.Max(4, 157 * Math.Min(temp, 100) / 100f), 4, 2);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            Skin.Prep(g);
            g.ScaleTransform(factor, factor);
            g.Clear(Skin.Base);
            Brand.Draw(g, 30, 27, 27);
            Skin.Label(g, "TalonSense", 49, 9, 145, 34, 17, Skin.Bright, true);
            Skin.Label(g, current == null ? "" : current.Supply.ToString(), 194, 10, 163, 34, 12.5f,
                       Skin.Muted, true, StringAlignment.Far);
            Reading(g, 18, "CPU", current == null ? 0 : current.Cpu, current == null ? -1 : current.RpmCpu,
                    Skin.Mint);
            Reading(g, 213, "GPU", current == null ? 0 : current.Gpu, current == null ? -1 : current.RpmGpu,
                    Skin.Blue);
            Skin.Label(g, "Power mode", 16, 146, 140, 27, 13, Skin.Muted, true);
            if (current != null && current.Profile == Mode.Default)
                Skin.Label(g, "Firmware default", 165, 146, 234, 27, 12, Skin.Muted, false,
                           StringAlignment.Far);
            Skin.Label(g, "Fan speed", 16, 221, 140, 27, 13, Skin.Muted, true);
            if (current != null && current.Fans == Cooling.Boost)
                Skin.Label(g, "CPU " + current.BoostCpu + "%    GPU " + current.BoostGpu + "%", 145, 221, 254,
                           27, 12, Skin.Mint, true, StringAlignment.Far);
            int end = H;
            if (expanded)
            {
                end += Extra;
                for (int i = 0; i < 2; i++)
                {
                    Skin.Label(g, i == 0 ? "CPU" : "GPU", 18, 306 + i * 40, 54, 32, 14, Skin.Muted, true);
                    Skin.Label(g, (i == 0 ? cpu : gpu) + "%", 113, 306 + i * 40, 57, 32, 15, Skin.Bright,
                               true, StringAlignment.Center);
                }
                Skin.Label(g, "Boost requests extra cooling above the automatic level.", 17, 384, 382, 27, 12,
                           Skin.Muted);
            }
            string info = message;
            if (String.IsNullOrEmpty(info))
            {
                if (current == null)
                    info = "Reading the laptop…";
                else if (!current.Supply.Ready)
                    info = "Manual fans require AC and at least 40% charge.";
                else
                    info = "Close to tray   ·   Right-click the icon to quit";
            }
            using (var b = new SolidBrush(warning ? Skin.Warm
                                          : busy  ? Skin.Blue
                                                  : Skin.Mint)) g.FillEllipse(b, 20, end - 26, 7, 7);
            Skin.Label(g, info, 33, end - 36, 366, 26, 12, warning ? Skin.Warm : Skin.Muted);
            using (var p = new Pen(Skin.Line, 1)) g.DrawRectangle(p, 0, 0, W - 1, end - 1);
        }
    }
}
