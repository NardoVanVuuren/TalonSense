// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
namespace TalonSense
{
    internal sealed class Fake : IFirmware
    {
        public bool Conflict { get; set; }
        public Supply Power { get; set; }
        public int ModeCode = 2, FanCode = 65, Cpu, Gpu, Temp = 70;
        public bool IgnoreMode, BadStatus, BreakSpeed, Unplug, IgnoreMax, Invalid;
        public bool MissingProfile, IgnoreAuto, LoseBoost;
        public int GpuTemp = 59;
        public int Writes;
        public int CpuRpm = 2545, GpuRpm = 2533;
        public bool Stalled;
        public Fake() { Power = new Supply { Known = true, Ac = true, Charge = 100 }; }
        public void Dispose() {}
        public void Delay(int n)
        {
            if (n == 500 && LoseBoost)
                Gpu = 40;
        }
        public ulong Get(string method, uint selector)
        {
            if (BadStatus || (MissingProfile && method == "GetGamingMiscSetting"))
                return 1;
            int data = -1;
            if (method == "GetGamingMiscSetting" && selector == 11)
                data = ModeCode;
            if (method == "GetGamingFanBehavior" && selector == 9)
                data = FanCode;
            if (method == "GetGamingFanSpeed")
                data = selector == 1 ? Cpu : selector == 4 ? Gpu : -1;
            if (method == "GetGamingSysInfo")
            {
                switch (selector)
                {
                case 0x101:
                    data = Temp;
                    break;
                case 0x201:
                    data = CpuRpm;
                    break;
                case 0x601:
                    data = Stalled ? 0 : GpuRpm;
                    break;
                case 0xA01:
                    data = GpuTemp;
                    break;
                }
            }
            if (data < 0)
                throw new Exception("Bad selector");
            return (ulong)data << 8;
        }
        public void Set(string method, ulong data)
        {
            if (!Control.Allowed(method, data))
            {
                Invalid = true;
                throw new Exception("Invalid write");
            }
            Writes++;
            if (IgnoreAuto && method == "SetGamingFanBehavior" && data == 0x410009)
                return;
            if (Unplug)
                Power = new Supply { Known = true, Ac = false, Charge = 88 };
            if (method == "SetGamingFanBehavior" && !(IgnoreMax && data == 0x820009))
                FanCode = (int)(data >> 16);
            if (method == "SetGamingFanSpeed")
            {
                if ((data & 255) == 4)
                    Gpu = (int)(data >> 8);
                if ((data & 255) == 1)
                {
                    if (BreakSpeed)
                        throw new Exception("Second fan refused");
                    Cpu = (int)(data >> 8);
                }
            }
            if (method == "SetGamingMiscSetting" && !IgnoreMode)
                ModeCode = (int)(data >> 8);
        }
    }
    internal static class Tests
    {
        static int n;
        static void Assert(bool ok, string msg)
        {
            if (!ok)
                throw new Exception(msg);
            n++;
        }
        static void Refuses(Action work, string label)
        {
            try
            {
                work();
            }
            catch (InvalidOperationException)
            {
                n++;
                return;
            }
            catch (ArgumentOutOfRangeException)
            {
                n++;
                return;
            }
            throw new Exception("Should have rejected " + label);
        }
        public static void Main()
        {
            Laptop.VerifyMachine("Acer", "Predator PHN16S-71", "V1.26");
            Refuses(() => Laptop.VerifyMachine("Other", "Predator PHN16S-71", "V1.26"), "wrong manufacturer");
            Refuses(() => Laptop.VerifyMachine("Acer", "Predator PHN16-71", "V1.26"), "wrong model");
            Refuses(() => Laptop.VerifyMachine("Acer", "Predator PHN16S-71", "V1.27"), "wrong BIOS");
            var f = new Fake();
            var c = new Control(f);
            var s = c.Snapshot();
            Assert(s.Profile == Mode.Default && s.Fans == Cooling.Auto && s.RpmCpu == 2545 &&
                       s.RpmGpu == 2533 && s.Gpu == 59,
                   "hardware sample");
            Assert(f.Writes == 0, "no writes on launch");
            f.Conflict = true;
            Refuses(() => c.Power(Mode.Quiet), "active OEM");
            Refuses(() => c.Fans(Cooling.Max), "active OEM fans");
            f.Conflict = false;
            Refuses(() => c.Power(Mode.Eco), "eco on AC");
            Refuses(() => c.Power(Mode.Default), "reserved profile");
            Refuses(() => c.Fans(Cooling.Boost, 24, 80), "low request");
            Refuses(() => c.Fans(Cooling.Boost, 50, 96), "high request");
            Assert(f.Writes == 0, "no mutation");
            f.Temp = 99;
            Refuses(() => c.Power(Mode.Turbo), "hot");
            f.Temp = 72;
            foreach (Mode m in new[] { Mode.Balanced, Mode.Performance, Mode.Turbo, Mode.Quiet })
            {
                c.Power(m);
                Assert(c.Snapshot().Profile == m, "profile readback");
            }
            f.IgnoreMode = true;
            Refuses(() => c.Power(Mode.Balanced), "firmware ignored command");
            f.IgnoreMode = false;
            f.Unplug = true;
            Refuses(() => c.Power(Mode.Performance), "power disconnected");
            Assert(c.Snapshot().Profile == Mode.Balanced, "battery fallback");
            f.Unplug = false;
            Refuses(() => c.Power(Mode.Quiet), "battery restrictions");
            Refuses(() => c.Fans(Cooling.Max), "battery max");
            c.Power(Mode.Eco);
            Assert(c.Snapshot().Profile == Mode.Eco, "eco");
            f.Power = new Supply { Known = true, Ac = true, Charge = 39 };
            Refuses(() => c.Power(Mode.Turbo), "low charge");
            f.Power = new Supply { Known = true, Ac = true, Charge = 40 };
            c.Power(Mode.Balanced);
            c.Fans(Cooling.Boost, 25, 95);
            s = c.Snapshot();
            Assert(s.Fans == Cooling.Boost && s.BoostCpu == 25 && s.BoostGpu == 95, "independent fans");
            f.Stalled = true;
            Refuses(() => c.Fans(Cooling.Boost, 55, 65), "stalled GPU");
            Assert(c.Snapshot().Fans == Cooling.Auto, "recovered from stalled GPU");
            f.Stalled = false;
            f.BreakSpeed = true;
            Refuses(() => c.Fans(Cooling.Boost, 45, 85), "partial write");
            Assert(c.Snapshot().Fans == Cooling.Auto, "recovered from partial");
            f.IgnoreMax = true;
            Refuses(() => c.Fans(Cooling.Max), "ignored mode");
            Assert(c.Snapshot().Fans == Cooling.Auto, "auto after mismatch");
            f.IgnoreMax = false;
            c.Fans(Cooling.Max);
            Assert(c.Snapshot().Fans == Cooling.Max, "max");
            f.FanCode = 0xC1;
            Refuses(() => c.Snapshot(), "mixed behavior");
            f.Conflict = true;
            f.Power = new Supply();
            c.Auto();
            Assert(f.FanCode == 65, "unconditional recovery");
            f.BadStatus = true;
            Refuses(() => c.Snapshot(), "firmware error");
            Assert(!f.Invalid, "allowlist");
            Assert(!Control.Allowed("SetGamingFanTable", 0) &&
                       !Control.Allowed("SetGamingFanSpeed", 0x3202) &&
                       !Control.Allowed("SetGamingMiscSetting", 0x20B) &&
                       !Control.Allowed("SetGamingFanBehavior", 0),
                   "arbitrary commands");
            f = new Fake();
            c = new Control(f);
            f.GpuTemp = 0;
            Refuses(() => c.Fans(Cooling.Boost, 50, 55), "unavailable GPU temp");
            Refuses(() => c.Power(Mode.Turbo), "missing sensor");
            f.GpuTemp = 88;
            Refuses(() => c.Fans(Cooling.Boost, 55, 60), "GPU too hot");
            f.GpuTemp = 60;
            f.FanCode = 0xC1;
            Refuses(() => c.Fans(Cooling.Max), "unknown initial fan combination");
            f.FanCode = 65;
            f.Power = new Supply { Known = false, Ac = true, Charge = 100 };
            Refuses(() => c.Power(Mode.Balanced), "power unknown");
            Refuses(() => c.Fans(Cooling.Max), "power unknown");
            f.Power = new Supply { Known = true, Ac = true, Charge = 255 };
            Refuses(() => c.Fans(Cooling.Max), "charge unknown");
            Assert(f.Writes == 0, "failed preflights never write");
            f.Power = new Supply { Known = true, Ac = true, Charge = 80 };
            f.LoseBoost = true;
            Refuses(() => c.Fans(Cooling.Boost, 45, 65), "boost changed during confirmation");
            Assert(f.FanCode == 65 && !c.OwnsFans, "late mismatch restores Auto");
            f.LoseBoost = false;
            f.Unplug = true;
            Refuses(() => c.Fans(Cooling.Max), "unplug during fan request");
            Assert(f.FanCode == 65 && !c.OwnsFans, "unplug restores Auto");
            f.Unplug = false;
            f.Power = new Supply { Known = true, Ac = true, Charge = 80 };
            c.Fans(Cooling.Max);
            f.MissingProfile = true;
            Refuses(() => c.Snapshot(), "lost profile after command");
            Assert(c.OwnsFans, "ownership survives failed refresh");
            f.IgnoreAuto = true;
            int before = f.Writes;
            Refuses(() => c.Auto(), "failed Auto");
            Assert(f.Writes == before + 3 && c.OwnsFans, "failed Auto bounded and still owned");
            f.IgnoreAuto = false;
            c.Auto();
            Assert(!c.OwnsFans && f.FanCode == 65, "recovered after fault");
            f.MissingProfile = false;
            f.FanCode = 130;
            Assert(c.Snapshot().Fans == Cooling.Max && !c.OwnsFans,
                   "manual cooling from another session is not claimed");
            Console.WriteLine("PASS - " + n + " checks, simulated hardware. No WMI calls.");
        }
    }
}
