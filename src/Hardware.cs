// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Management;
using System.Security.Principal;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;

namespace TalonSense
{
    internal enum Mode
    {
        Quiet = 0,
        Balanced = 1,
        Default = 2,
        Performance = 4,
        Turbo = 5,
        Eco = 6
    }
    internal enum Cooling
    {
        Auto = 1,
        Max = 2,
        Boost = 3
    }

    internal struct Supply
    {
        public bool Known, Ac;
        public int Charge;
        public bool Ready
        {
            get
            {
                return Known && Ac && Charge >= 40 && Charge <= 100;
            }
        }
        public override string ToString()
        {
            return !Known ? "Power source unknown"
                          : (Ac ? "Plugged in" : "On battery") +
                                (Charge >= 0 && Charge <= 100 ? "  " + Charge + "%" : "");
        }
    }

    internal interface IFirmware : IDisposable
    {
        ulong Get(string method, uint selector);
        void Set(string method, ulong payload);
        Supply Power { get; }
        bool Conflict { get; }
        void Delay(int milliseconds);
    }

    internal sealed class Laptop : IFirmware
    {
        [StructLayout(LayoutKind.Sequential)]
        struct PowerStatus
        {
            public byte Line, Flags, Percent, Saver;
            public uint SecondsLeft, FullSeconds;
        }
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool GetSystemPowerStatus(out PowerStatus info);
        readonly ManagementObject device;
        const string ClassName = "AcerGamingFunction";

        public static void VerifyMachine(string manufacturer, string model, string bios)
        {
            if (manufacturer != "Acer" || model != "Predator PHN16S-71" || bios != "V1.26")
                throw new InvalidOperationException(
                    "Hardware or BIOS changed. Revalidate PHN16S-71 V1.26 before use.");
        }
        public static bool Elevated
        {
            get
            {
                using (var id = WindowsIdentity.GetCurrent())
                {
                    return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
        }
        static ManagementObject Single(string nameSpace, string query)
        {
            using (var search = new ManagementObjectSearcher(nameSpace, query))
            using (var rows = search.Get())
            {
                if (rows.Count != 1)
                    throw new InvalidOperationException("Expected one device for " + query);
                foreach (ManagementObject row in rows)
                    return row;
            }
            throw new InvalidOperationException("Missing hardware.");
        }
        public Laptop()
        {
            if (!Elevated)
                throw new UnauthorizedAccessException("Windows needs administrator access to read the fans.");
            using (var pc = Single(@"root\cimv2", "SELECT Manufacturer,Model FROM Win32_ComputerSystem"))
            using (var bios = Single(@"root\cimv2", "SELECT SMBIOSBIOSVersion FROM Win32_BIOS"))
                VerifyMachine((string)pc["Manufacturer"], (string)pc["Model"],
                              (string)bios["SMBIOSBIOSVersion"]);
            device = Single(@"root\wmi", "SELECT * FROM " + ClassName + " WHERE Active=TRUE");
        }
        public Supply Power
        {
            get
            {
                PowerStatus p;
                bool ok = GetSystemPowerStatus(out p);
                return new Supply { Known = ok && p.Line <= 1, Ac = p.Line == 1, Charge = p.Percent };
            }
        }
        public bool Conflict
        {
            get
            {
                foreach (var name in new[] { "AcerCentralService", "AcerSystemCentralService",
                                             "AcerHardwareService", "AcerSysHardwareService",
                                             "PredatorSenseService", "PredatorSense", "PreySense" })
                {
                    var processes = Process.GetProcessesByName(name);
                    foreach (var p in processes)
                        p.Dispose();
                    if (processes.Length > 0)
                        return true;
                }
                return false;
            }
        }
        ulong Invoke(string method, object arg)
        {
            using (var args = device.GetMethodParameters(method))
            {
                args["gmInput"] = arg;
                using (var reply = device.InvokeMethod(
                           method, args, new InvokeMethodOptions { Timeout = TimeSpan.FromSeconds(4) }))
                {
                    // System.Management exposes just gmOutput on this BIOS. CIM's
                    // synthetic boolean ReturnValue isn't in the WMI output schema.
                    if (reply == null || reply["gmOutput"] == null)
                        throw new InvalidOperationException(method + " returned no status.");
                    foreach (PropertyData field in reply.Properties)
                        if (field.Name == "ReturnValue" && !Object.Equals(field.Value, true))
                            throw new InvalidOperationException(method + " failed.");
                    return Convert.ToUInt64(reply["gmOutput"]);
                }
            }
        }
        public ulong Get(string method, uint selector)
        {
            if (method != "GetGamingMiscSetting" && method != "GetGamingFanBehavior" &&
                method != "GetGamingFanSpeed" && method != "GetGamingSysInfo")
                throw new ArgumentException("Unexpected query");
            return Invoke(method, selector);
        }
        public void Set(string method, ulong payload)
        {
            if (!Control.Allowed(method, payload))
                throw new ArgumentException("Invalid firmware request");
            ulong status = Invoke(method, payload);
            if (status != 0)
                throw new InvalidOperationException(method + " rejected (0x" + status.ToString("X") + ").");
        }
        public void Delay(int milliseconds) { Thread.Sleep(milliseconds); }
        public void Dispose() { device.Dispose(); }
    }
}
