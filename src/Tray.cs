// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Threading;

namespace TalonSense
{
    internal sealed partial class Flyout
    {
        int reads;
        Action queuedChange;
        string queuedProgress;
        internal bool IsPolling
        {
            get
            {
                return timer.Enabled;
            }
        }
        internal int ReadCount
        {
            get
            {
                return reads;
            }
        }
        internal void SetupTray()
        {
            var appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Icon = appIcon;
            menu = new ContextMenuStrip();
            menu.Items.Add("Open TalonSense", null, delegate { Reveal(); });
            menu.Items.Add("Automatic cooling", null, delegate { SetAuto(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quit", null, delegate { Shutdown(); });
            icon = new NotifyIcon { Icon = appIcon, Text = "TalonSense", ContextMenuStrip = menu };
            icon.MouseClick += delegate(object o, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (Visible && ContainsFocus)
                        HidePanel();
                    else
                        Reveal();
                }
            };
            icon.Visible = true;
        }
        internal void PositionPanel()
        {
            var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
            int inset = D(12);
            if (Height > screen.Height - 2 * inset || Width > screen.Width - 2 * inset)
                EnableLayout(Math.Min((screen.Height - 2 * inset) / (float)(H + (expanded ? Extra : 0)),
                                      (screen.Width - 2 * inset) / (float)W));
            Location = new Point(screen.Right - Width - inset, screen.Bottom - Height - inset);
        }
        internal void Reveal()
        {
            if (quitting)
                return;
            var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
            if (!Visible)
                Location = new Point(screen.Left + 10, screen.Top + 10);
            EnableLayout(Math.Max(1, GetDpiForWindow(Handle) / 96f));
            int round = 2;
            DwmSetWindowAttribute(Handle, 33, ref round, 4);
            PositionPanel();
            hidePending = false;
            if (!Visible)
                Show();
            Activate();
            if (!busy)
                Execute(null, null);
            timer.Start();
        }
        internal void HidePanel()
        {
            if (busy && !String.IsNullOrEmpty(message) && !warning)
            {
                hidePending = true;
                return;
            }
            timer.Stop();
            Hide();
            expanded = false;
            current = null;
            message = "";
            warning = false;
        }
        void SetAuto()
        {
            if (busy)
            {
                autoPending = true;
                return;
            }
            Expand(false);
            Execute(delegate { control.Auto(); }, "Restoring automatic cooling…");
        }
        static string ShortError(string error)
        {
            if (error.Contains("Another Acer"))
                return "Another controller is active. Close it first.";
            if (error.Contains("cool down") || error.Contains("until the laptop cools"))
                return "Laptop is hot. Use Auto or Max and let it cool.";
            if (error.Contains("Recovery failed") || error.Contains("recovery failed"))
                return "Recovery failed. Try Auto now.";
            if (error.Contains("Restored Auto"))
                return "Fan request failed. Restored Auto.";
            if (error.StartsWith("Power source"))
                return "Power source changed. Check settings.";
            if (error.Length < 55)
                return error;
            return "Could not confirm the change. Check the readings.";
        }
        internal async void Execute(Action job, string progress)
        {
            if (quitting)
                return;
            // A button clicked during a periodic refresh must not silently
            // disappear. Never queue changes behind another write.
            if (busy)
            {
                if (job != null && queuedChange == null && String.IsNullOrEmpty(message))
                {
                    queuedChange = job;
                    queuedProgress = progress;
                    message = progress;
                    UpdateKeys();
                }
                return;
            }
            busy = true;
            if (job != null)
            {
                message = progress;
                warning = false;
                UpdateKeys();
            }
            try
            {
                State next = await Task.Run(delegate {
                    if (job != null)
                        job();
                    try
                    {
                        return control.Snapshot();
                    }
                    catch (Exception readError)
                    {
                        if (job == null || !control.OwnsFans)
                            throw;
                        try
                        {
                            control.Auto();
                        }
                        catch (Exception restore)
                        {
                            throw new InvalidOperationException("Auto recovery failed. " + restore.Message);
                        }
                        throw new InvalidOperationException(readError.Message + " Restored Auto.");
                    }
                });
                reads++;
                if (Visible)
                    current = next;
                if (job != null)
                {
                    if (expanded && next.Fans == Cooling.Boost)
                        Expand(false);
                    message = "";
                    warning = false;
                    tips.SetToolTip(this, null);
                }
                else if (warning && message == "Read failed. Retrying…")
                {
                    warning = false;
                    message = "";
                }
                if (!next.Supply.Ready && control.OwnsFans)
                    autoPending = true;
            }
            catch (Exception ex)
            {
                current = null;
                message = job == null ? "Read failed. Retrying…" : ShortError(ex.Message);
                tips.SetToolTip(this, ex.Message);
                warning = true;
                hidePending = false;
                if (job != null && icon != null && !Visible)
                    icon.ShowBalloonTip(5000, "TalonSense", ex.Message, ToolTipIcon.Warning);
            }
            finally
            {
                busy = false;
                var change = queuedChange;
                queuedChange = null;
                if (Visible)
                    UpdateKeys();
                if (autoPending)
                {
                    autoPending = false;
                    SetAuto();
                }
                else if (exitPending)
                {
                    exitPending = false;
                    Shutdown();
                }
                else if (change != null && current != null)
                    Execute(change, queuedProgress);
                else if (hidePending)
                {
                    hidePending = false;
                    HidePanel();
                }
            }
        }
        internal async void Shutdown()
        {
            if (quitting)
                return;
            if (busy)
            {
                exitPending = true;
                return;
            }
            quitting = true;
            timer.Stop();
            if (control.OwnsFans)
            {
                busy = true;
                message = "Restoring automatic cooling…";
                UpdateKeys();
                try
                {
                    await Task.Run(delegate { control.Auto(); });
                }
                catch (Exception ex)
                {
                    if (MessageBox.Show(
                            "Could not restore Auto. " + ex.Message +
                                "\n\nQuit and leave the current fan setting? Choose No to try Auto again.",
                            "TalonSense", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                            MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    {
                        quitting = false;
                        busy = false;
                        Reveal();
                        return;
                    }
                }
            }
            busy = false;
            Close();
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0010 && !quitting)
            {
                HidePanel();
                return;
            }
            if (m.Msg == 0x0218 && (m.WParam.ToInt64() == 10 || m.WParam.ToInt64() == 18) &&
                control.OwnsFans && !quitting)
            {
                if (SystemInformation.PowerStatus.PowerLineStatus != PowerLineStatus.Online)
                    BeginInvoke(new Action(SetAuto));
            }
            if (m.Msg == Program.ShowMessage && Program.ShowMessage != 0)
            {
                BeginInvoke(new Action(Reveal));
                return;
            }
            base.WndProc(ref m);
            if (m.Msg == 0x02E0 && Visible)
            {
                EnableLayout((m.WParam.ToInt32() & 65535) / 96f);
                PositionPanel();
            }
            if (m.Msg == 0x84 && m.Result.ToInt32() == 1)
            {
                var pt = PointToClient(Cursor.Position);
                if (pt.Y < D(48) && pt.X < D(356))
                    m.Result = (IntPtr)2;
            }
        }
        protected override bool ProcessCmdKey(ref Message msg, Keys key)
        {
            if (key == Keys.Escape)
            {
                if (expanded && !busy)
                    Expand(false);
                else
                    HidePanel();
                return true;
            }
            return base.ProcessCmdKey(ref msg, key);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timer.Dispose();
                if (icon != null)
                {
                    icon.Visible = false;
                    icon.Dispose();
                    icon = null;
                }
                if (menu != null)
                {
                    menu.Dispose();
                    menu = null;
                }
                tips.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int RegisterWindowMessage(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll")]
        static extern bool PostMessage(IntPtr handle, int msg, IntPtr w, IntPtr l);
        // Keep the lock and reveal message compatible with the early local build.
        public static readonly int ShowMessage = RegisterWindowMessage("FanPower.PHN16S71.Reveal.1");
        [STAThread]
        public static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                using (var gate = new Mutex(false, @"Global\FanPower.PHN16S71.Control"))
                {
                    try
                    {
                        if (!gate.WaitOne(0))
                        {
                            var existing = FindWindow(null, "TalonSense");
                            if (existing == IntPtr.Zero)
                                existing = FindWindow(null, "Fan & Power");
                            if (existing != IntPtr.Zero && ShowMessage != 0)
                                PostMessage(existing, ShowMessage, IntPtr.Zero, IntPtr.Zero);
                            else
                                MessageBox.Show("The controller is busy. Try again shortly.", "TalonSense");
                            return 0;
                        }
                    }
                    catch (AbandonedMutexException)
                    {
                    }
                    try
                    {
                        using (var hw = new Laptop())
                        using (var ui = new Flyout(new Control(hw)))
                        {
                            if (hw.Conflict)
                                throw new InvalidOperationException(
                                    "Another controller is running. Close other fan utilities before opening TalonSense.");
                            ui.SetupTray();
                            bool startHidden = args.Length == 1 && args[0] == "--tray";
                            ui.Shown += delegate
                            {
                                ui.BeginInvoke(startHidden ? new Action(ui.HidePanel)
                                                           : new Action(ui.Reveal));
                            };
                            ui.Location = new Point(-8000, -8000);
                            Application.Run(ui);
                        }
                    }
                    finally
                    {
                        gate.ReleaseMutex();
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "TalonSense", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 1;
            }
        }
    }
}
