// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Globalization;

namespace TalonSense
{
    internal sealed class State
    {
        public Mode Profile;
        public Cooling Fans;
        public int Cpu, Gpu, RpmCpu, RpmGpu, BoostCpu, BoostGpu;
        public Supply Supply;
        public override string ToString()
        {
            string level = Fans == Cooling.Boost ? " " + BoostCpu + "/" + BoostGpu + "%" : "";
            return String.Format(CultureInfo.InvariantCulture,
                                 "{0} | {1} | {2}{3} | CPU {4} C {5} RPM | GPU {6} C {7} RPM", Supply,
                                 Profile, Fans, level, Cpu, RpmCpu, Gpu, RpmGpu);
        }
    }

    // PHN16S-71 firmware protocol. Values are requests to the embedded controller.
    // No raw EC, MSR, registry, fan-table, clock or voltage writes.
    internal sealed class Control
    {
        readonly IFirmware io;
        public Control(IFirmware firmware) { io = firmware; }
        // A failed read after a successful write must not lose the obligation
        // to restore Auto on exit. Only a confirmed Auto clears ownership.
        volatile bool ownsFans;
        internal bool OwnsFans
        {
            get
            {
                return ownsFans;
            }
        }
        const string SetProfile = "SetGamingMiscSetting", SetFans = "SetGamingFanBehavior",
                     SetSpeed = "SetGamingFanSpeed";
        public static bool Allowed(string method, ulong data)
        {
            switch (method)
            {
            case SetProfile:
                return data == 0x00B || data == 0x10B || data == 0x40B || data == 0x50B || data == 0x60B;
            case SetFans:
                return data == 0x410009 || data == 0x820009 || data == 0xC30009;
            case SetSpeed:
                return ((data & 255) == 1 || (data & 255) == 4) && (data >> 8) >= 25 && (data >> 8) <= 95;
            default:
                return false;
            }
        }
        int Read(string method, uint selector, int max)
        {
            ulong raw = io.Get(method, selector);
            if ((raw & 255) != 0 || (raw >> 8) > (ulong)max)
                throw new InvalidOperationException(method + " returned unexpected data 0x" +
                                                    raw.ToString("X"));
            return (int)(raw >> 8);
        }
        Mode Profile()
        {
            int code = Read("GetGamingMiscSetting", 11, 255);
            if (!Enum.IsDefined(typeof(Mode), code))
                throw new InvalidOperationException("Unknown power profile " + code);
            return (Mode)code;
        }
        Cooling FanMode()
        {
            int code = Read("GetGamingFanBehavior", 9, 255);
            switch (code)
            {
            case 0x41:
                return Cooling.Auto;
            case 0x82:
                return Cooling.Max;
            case 0xC3:
                return Cooling.Boost;
            default:
                throw new InvalidOperationException("Unexpected fan modes 0x" + code.ToString("X") +
                                                    ". Choose Auto.");
            }
        }
        int Speed(uint id) { return Read("GetGamingFanSpeed", id, 100); }
        int Sensor(uint id, int max) { return Read("GetGamingSysInfo", (id << 8) | 1, max); }
        public State Snapshot()
        {
            var s = new State { Supply = io.Power,        Profile = Profile(),       Fans = FanMode(),
                                Cpu = Sensor(1, 120),     RpmCpu = Sensor(2, 12000), Gpu = Sensor(10, 120),
                                RpmGpu = Sensor(6, 12000) };
            if (s.Fans == Cooling.Auto)
                ownsFans = false;
            if (s.Fans == Cooling.Boost)
            {
                s.BoostCpu = Speed(1);
                s.BoostGpu = Speed(4);
            }
            return s;
        }
        public void CheckExclusive()
        {
            if (io.Conflict)
                throw new InvalidOperationException(
                    "Another Acer controller is running. Close competing controllers before making changes.");
        }
        public static bool CanSelect(Mode mode, Supply power)
        {
            if (!power.Known)
                return false;
            if (mode == Mode.Balanced)
                return true;
            if (mode == Mode.Eco)
                return !power.Ac;
            return power.Ready && (mode == Mode.Quiet || mode == Mode.Performance || mode == Mode.Turbo);
        }
        void Verify(Func<bool> matches, string name)
        {
            for (int i = 0; i < 10; i++)
            {
                io.Delay(160);
                if (matches())
                {
                    io.Delay(200);
                    if (matches())
                        return;
                }
            }
            throw new InvalidOperationException("Could not confirm " + name + " on the laptop.");
        }
        void WriteProfile(Mode mode)
        {
            io.Set(SetProfile, ((ulong)mode << 8) | 11);
            Verify(delegate { return Profile() == mode; }, mode.ToString());
        }
        void CheckTemperature()
        {
            int cpu = Sensor(1, 120), gpu = Sensor(10, 120);
            if (cpu == 0 || gpu == 0)
                throw new InvalidOperationException("No temperature reading. Choose Auto or Max.");
            if (cpu >= 97 || gpu >= 88)
                throw new InvalidOperationException(
                    "Wait for the laptop to cool down before switching modes.");
        }
        public void Power(Mode mode)
        {
            CheckExclusive();
            var was = Profile();
            if (!CanSelect(mode, io.Power))
                throw new InvalidOperationException(
                    "This mode is unavailable on the current power source or charge.");
            if (mode != Mode.Balanced && mode != Mode.Eco)
                CheckTemperature();
            try
            {
                WriteProfile(mode);
                if (!CanSelect(mode, io.Power))
                    throw new InvalidOperationException("Power source changed.");
            }
            catch (Exception ex)
            {
                var fallback = CanSelect(was, io.Power) ? was : Mode.Balanced;
                try
                {
                    WriteProfile(fallback);
                }
                catch (Exception restore)
                {
                    throw new InvalidOperationException(ex.Message + " Profile recovery failed. " +
                                                        restore.Message);
                }
                throw new InvalidOperationException(ex.Message + " Restored " + fallback + ".");
            }
        }
        public void Auto()
        {
            // Recovery must still work if telemetry or power source checks fail.
            for (int i = 0;; i++)
            {
                try
                {
                    io.Set(SetFans, 0x410009);
                    Verify(delegate { return FanMode() == Cooling.Auto; }, "automatic cooling");
                    ownsFans = false;
                    return;
                }
                catch
                {
                    if (i >= 2)
                        throw;
                    io.Delay(350);
                }
            }
        }
        public void Fans(Cooling target, int cpu = 0, int gpu = 0)
        {
            if (target == Cooling.Auto)
            {
                Auto();
                return;
            }
            if (target != Cooling.Max && target != Cooling.Boost)
                throw new ArgumentOutOfRangeException("target");
            if (target == Cooling.Boost && (cpu < 25 || cpu > 95 || gpu < 25 || gpu > 95))
                throw new ArgumentOutOfRangeException("Boost must be between 25 and 95 percent.");
            CheckExclusive();
            if (!io.Power.Ready)
                throw new InvalidOperationException(
                    "Connect AC power and charge to at least 40% for manual cooling.");
            if (target == Cooling.Boost)
                CheckTemperature();
            var previous = FanMode();
            ownsFans = true;
            try
            {
                if (target == Cooling.Max)
                    io.Set(SetFans, 0x820009);
                else
                {
                    // Do not reinitialise the controller on every adjustment.
                    if (previous != Cooling.Boost)
                        io.Set(SetFans, 0xC30009);
                    io.Set(SetSpeed, ((ulong)gpu << 8) | 4);
                    io.Set(SetSpeed, ((ulong)cpu << 8) | 1);
                }
                Verify(delegate {
                    return FanMode() == target &&
                           (target != Cooling.Boost || (Speed(1) == cpu && Speed(4) == gpu));
                }, target.ToString());
                // A setting can be accepted before the tachometers respond.
                // Require two consecutive running samples, including during a cold start.
                int running = 0;
                for (int i = 0; i < 10; i++)
                {
                    io.Delay(500);
                    if (!io.Power.Ready)
                        throw new InvalidOperationException("Power source changed.");
                    int cpuRpm = Sensor(2, 12000), gpuRpm = Sensor(6, 12000);
                    running = (cpuRpm >= 900 && gpuRpm >= 900) ? running + 1 : 0;
                    if (i >= 3 && running >= 2)
                        break;
                }
                if (running < 2 || FanMode() != target ||
                    (target == Cooling.Boost && (Speed(1) != cpu || Speed(4) != gpu)))
                    throw new InvalidOperationException("Fan response was not confirmed.");
            }
            catch (Exception ex)
            {
                try
                {
                    Auto();
                }
                catch (Exception restore)
                {
                    throw new InvalidOperationException(ex.Message + " Auto recovery failed. " +
                                                        restore.Message);
                }
                throw new InvalidOperationException(ex.Message + " Restored Auto.");
            }
        }
    }
}
