// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Threading;
using System.Diagnostics;

namespace TalonSense
{
    internal static class QA
    {
        static Flyout ui;
        static Fake hw;
        static int count;
        static void OK(bool value, string message)
        {
            if (!value)
                throw new Exception("FAILED " + message);
            count++;
            Console.WriteLine("OK " + message);
        }
        static void Pump(int ms)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                Application.DoEvents();
                Thread.Sleep(8);
            } while (clock.ElapsedMilliseconds < ms);
        }
        static void Ready()
        {
            var clock = Stopwatch.StartNew();
            do
            {
                Pump(20);
                if (clock.ElapsedMilliseconds > 4500)
                    throw new Exception("Action timeout");
            } while (ui.busy);
        }
        static Key Button(string text)
        {
            foreach (Key k in ui.Controls)
                if (k.Text == text || k.AccessibleName == text)
                    return k;
            throw new Exception("No button " + text);
        }
        static void Click(string text)
        {
            Key k = Button(text);
            if (!k.Enabled || !k.Visible)
                throw new Exception("Cannot click " + text);
            k.PerformClick();
            Ready();
        }
        static void Capture(string name, float scale)
        {
            ui.EnableLayout(scale);
            ui.UpdateKeys();
            ui.Update();
            using (var bmp = new Bitmap(ui.Width, ui.Height))
            {
                ui.DrawToBitmap(bmp, new Rectangle(0, 0, bmp.Width, bmp.Height));
                bmp.Save("evidence/" + name + ".png", ImageFormat.Png);
            }
        }
        static void Refresh()
        {
            ui.Execute(null, null);
            Ready();
        }
        [STAThread]
        public static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            int result = 1;
            EventHandler start = null;
            start = delegate
            {
                Application.Idle -= start;
                try
                {
                    result = Exercise();
                }
                finally
                {
                    Application.ExitThread();
                }
            };
            Application.Idle += start;
            Application.Run();
            return result;
        }
        static int Exercise()
        {
            try
            {
                Directory.CreateDirectory("evidence");
                hw = new Fake { ModeCode = 1, Temp = 66 };
                using (ui = new Flyout(new Control(hw)))
                {
                    ui.StartPosition = FormStartPosition.Manual;
                    ui.Location = new Point(-8000, -8000);
                    ui.Show();
                    System.Windows.Forms.Control.CheckForIllegalCrossThreadCalls = true;
                    SynchronizationContext.SetSynchronizationContext(
                        new WindowsFormsSynchronizationContext());
                    Refresh();
                    OK(hw.Writes == 0 && Button("Balanced").Selected && Button("Auto").Selected,
                       "startup reads only");
                    Capture("normal-100", 1);
                    Capture("normal-150", 1.5f);
                    Capture("normal-200", 2);
                    Click("Performance");
                    OK(hw.ModeCode == 4 && Button("Performance").Selected, "Performance");
                    Capture("performance", 1.5f);
                    Click("Boost");
                    ui.Location = new Point(-8000, -8000);
                    OK(hw.Writes == 1 && Button("Apply").Visible, "Boost drafts without a write");
                    Capture("boost", 1.5f);
                    Click("Increase CPU boost");
                    Capture("step1", 1.5f);
                    Click("Decrease GPU boost");
                    Capture("step2", 1.5f);
                    Click("Decrease GPU boost");
                    Capture("adjust", 1.5f);
                    Click("Apply");
                    ui.Location = new Point(-8000, -8000);
                    OK(hw.Cpu == 60 && hw.Gpu == 55 && Button("Boost").Selected && !Button("Apply").Visible,
                       "independent inputs");
                    hw.CpuRpm = 4580;
                    hw.GpuRpm = 4310;
                    hw.Temp = 61;
                    Refresh();
                    Capture("applied", 1.5f);
                    Click("Max");
                    OK(hw.FanCode == 130 && Button("Max").Selected, "Max");
                    hw.CpuRpm = 4950;
                    hw.GpuRpm = 4820;
                    Refresh();
                    Capture("max", 1.5f);
                    Click("Auto");
                    hw.CpuRpm = 4210;
                    hw.GpuRpm = 4114;
                    Refresh();
                    Capture("auto", 1.5f);
                    Click("Balanced");
                    hw.Temp = 64;
                    hw.CpuRpm = 2820;
                    hw.GpuRpm = 2792;
                    Refresh();
                    OK(hw.FanCode == 65 && hw.ModeCode == 1, "Balanced Auto");
                    Capture("restored", 1.5f);
                    hw.Power = new Supply { Known = true, Ac = false, Charge = 83 };
                    Refresh();
                    OK(Button("Eco").Enabled && !Button("Max").Enabled && !Button("Boost").Enabled &&
                           !Button("Turbo").Enabled && Button("Auto").Enabled,
                       "battery gate");
                    Capture("battery", 1.5f);
                    Click("Eco");
                    OK(hw.ModeCode == 6, "battery mode");
                    hw.Power = new Supply { Known = true, Ac = true, Charge = 35 };
                    Refresh();
                    OK(!Button("Performance").Enabled && Button("Balanced").Enabled, "low charge");
                    hw.Power = new Supply { Known = true, Ac = true, Charge = 95 };
                    Refresh();
                    Click("Balanced");
                    hw.Stalled = true;
                    Click("Max");
                    OK(ui.warning && hw.FanCode == 65, "failed movement restores Auto");
                    hw.Stalled = false;
                    Refresh();
                    Capture("error", 1.5f);
                    hw.BadStatus = true;
                    Refresh();
                    OK(ui.current == null && !Button("Performance").Enabled && Button("Auto").Enabled,
                       "read failure hides stale values");
                    hw.BadStatus = false;
                    Refresh();
                    OK(!ui.warning, "recovers from transient read failure");
                    hw.MissingProfile = true;
                    Click("Max");
                    OK(ui.warning && hw.FanCode == 65 && ui.current == null,
                       "post-write read failure restores Auto");
                    hw.MissingProfile = false;
                    Refresh();
                    Click("Auto");
                    ui.Execute(null, null);
                    Button("Performance").PerformClick();
                    Ready();
                    OK(hw.ModeCode == 4 && Button("Performance").Selected,
                       "click during refresh is applied once ready");
                    Click("Balanced");
                    Click("Max");
                    hw.Power = new Supply { Known = true, Ac = false, Charge = 80 };
                    Refresh();
                    OK(hw.FanCode == 65 && Button("Auto").Selected, "change to battery restores Auto");
                    hw.Power = new Supply { Known = true, Ac = true, Charge = 80 };
                    Refresh();
                    ui.Reveal();
                    ui.Location = new Point(-8000, -8000);
                    Ready();
                    OK(ui.IsPolling, "pop-up starts refresh");
                    Click("Hide to tray");
                    int n = ui.ReadCount;
                    Pump(3000);
                    OK(!ui.Visible && !ui.IsPolling && n == ui.ReadCount,
                       "tray stops sensor reads for a full interval");
                    ui.Reveal();
                    ui.Location = new Point(-8000, -8000);
                    Ready();
                    Click("Max");
                    ui.Shutdown();
                    Ready();
                    OK(hw.FanCode == 65 && !ui.Visible, "quit with manual cooling restores Auto");
                }
                Console.WriteLine("PASS " + count + " window checks (simulated hardware)");
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
        }
    }
}
