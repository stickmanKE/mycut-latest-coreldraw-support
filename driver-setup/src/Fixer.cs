using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using PlotterLink;

namespace PlotterDriverSetup
{
    public class Outcome { public bool Ready, Restart; public string Text; }

    /// <summary>What the fixer needs from Windows. Tests replace these.</summary>
    public class Actions
    {
        public Func<List<Device>> Find = () => Devices.Find(new List<string>());
        /// <summary>Installs one INF; returns true when Windows wants a restart. Throws Win32Exception.</summary>
        public Func<string, bool> InstallInf = Fixer.InstallInf;
        /// <summary>USB ID to the title of the installed driver, or null when there is none. Second result: restart wanted.</summary>
        public Func<string, Action<string>, Action<bool>, Tuple<string, bool>> Online = (id, say, critical) =>
        {
            bool restart; string title = WindowsUpdate.Install(id, say, critical, out restart);
            return Tuple.Create(title, restart);
        };
        public int WaitMs = 15000;
    }

    public class Fixer
    {
        readonly Actions act;
        public Fixer(Actions a) { act = a; }

        /// <summary>True when installing a driver can help this device.</summary>
        public static bool CanFix(Finding f)
        {
            if (f == null || f.Level != Level.Problem || f.Device == null) return false;
            string id = Diagnosis.Id(f.Device); int p = f.Device.Problem;
            if (id == "" || id == "0000:0002") return false;
            if (p == 22 || p == 14 || p == 43) return false;      // switched off, restart needed, bad cable
            if (p == 10 && id.StartsWith("067B:")) return false;  // chip that the current driver rejects
            return true;
        }

        /// <summary>True when a driver is missing for a chip that plotters use.</summary>
        public static bool IsPlotterChip(Finding f) { return CanFix(f) && Diagnosis.Chip(Diagnosis.Id(f.Device)) != null; }

        /// <summary>For the program that started this one: a USB plotter connection works and none is waiting for a driver.</summary>
        public static bool PlotterReady(IList<Finding> all)
        {
            return !all.Any(IsPlotterChip) && all.Any(f => f.Port != null && f.Device != null && Diagnosis.Id(f.Device) != "");
        }

        /// <summary>Tries the driver folders first, because they need no internet, then Windows Update.</summary>
        public Outcome Fix(Device device, IEnumerable<string> folders, bool online, Action<string> say, Action<bool> critical)
        {
            string id = Diagnosis.Id(device); bool restart = false; string trouble = null;
            var infs = new List<string>();
            foreach (var folder in folders) { infs = Packages.Matching(folder, id); if (infs.Count > 0) break; }
            if (infs.Count > 0)
            {
                critical(true);
                try
                {
                    foreach (var inf in infs)
                    {
                        say("Installing " + Path.GetFileName(inf) + " from the drivers folder");
                        try { restart |= act.InstallInf(inf); }
                        catch (Win32Exception e) { trouble = "The driver " + Path.GetFileName(inf) + " could not be installed: " + Explain(e); }
                    }
                }
                finally { critical(false); }
                var done = Wait(id, restart, say); if (done != null) return done;
                if (trouble == null) trouble = "The driver in the drivers folder was installed, but the plotter still has no working port.";
            }
            else if (!online) trouble = "That folder has no driver for this device (USB ID " + id + ").";

            if (online)
            {
                try
                {
                    // Twice, because the second half of an FTDI driver is only offered once the first half works.
                    for (int round = 0; round < 2; round++)
                    {
                        var got = act.Online(id, say, critical);
                        if (got.Item1 == null)
                        {
                            if (round == 0) trouble = Join(trouble, "Windows Update has no driver for this device (USB ID " + id + ").");
                            break;
                        }
                        restart |= got.Item2;
                        var done = Wait(id, restart, say); if (done != null) return done;
                        if (round == 0) trouble = Join(trouble, "Windows Update installed a driver, but the plotter still has no working port.");
                    }
                }
                catch (Exception e) { trouble = Join(trouble, WindowsUpdate.Explain(e)); }
            }
            return new Outcome { Restart = restart, Text = trouble };
        }

        static string Join(string a, string b) { return a == null ? b : a + " " + b; }

        // Windows starts the device a few seconds after the install returns.
        Outcome Wait(string id, bool restart, Action<string> say)
        {
            say("Waiting for Windows to start the plotter's port");
            int until = Environment.TickCount + act.WaitMs;
            while (true)
            {
                var all = act.Find();
                var mine = Diagnosis.Explain(all).Where(f => f.Device != null && Diagnosis.Id(f.Device) == id).ToList();
                if (mine.Any(f => f.Port != null) && !mine.Any(f => f.Level == Level.Problem))
                    return new Outcome { Ready = true, Restart = restart, Text = "Done. " + mine.First(f => f.Port != null).Title + " is ready." };
                if (restart || mine.Any(f => f.Device.Problem == 14))
                    return new Outcome { Restart = true, Text = "The driver is installed. Restart the computer to finish." };
                if (Environment.TickCount - until >= 0) return null;
                Thread.Sleep(Math.Min(500, act.WaitMs));
            }
        }

        static string Explain(Win32Exception e)
        {
            switch ((uint)e.NativeErrorCode)
            {
                case 0xE000022F: case 0xE0000242: case 0xE0000247: case 0x800B0100: case 0x800B0109:
                    return "Windows does not accept its signature. Use the driver from the chip maker's own site.";
                case 0xE0000235: return "this program does not match the type of Windows on this computer.";
                case 1223: return "it was cancelled.";
                default: return e.Message + " (code " + ((uint)e.NativeErrorCode).ToString("X8") + ")";
            }
        }

        /// <summary>Windows checks the package's signature itself and refuses one that was changed.</summary>
        public static bool InstallInf(string inf)
        {
            bool restart;
            if (DiInstallDriver(IntPtr.Zero, Path.GetFullPath(inf), 0, out restart)) return restart;
            int code = Marshal.GetLastWin32Error();
            if (code == 259) return restart; // stored, but this part has no device yet or is up to date
            throw new Win32Exception(code);
        }

        [DllImport("newdev.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "DiInstallDriverW")]
        static extern bool DiInstallDriver(IntPtr window, string inf, int flags, [MarshalAs(UnmanagedType.Bool)] out bool restart);
    }
}
