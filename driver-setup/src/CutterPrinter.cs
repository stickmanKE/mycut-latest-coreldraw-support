using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PlotterDriverSetup
{
    /// <summary>Adds a Windows printer on the plotter's USB port, for cutting programs that need one. It uses the
    /// plain "Generic / Text Only" driver that is part of Windows and passes the program's HPGL on unchanged.</summary>
    public static class CutterPrinter
    {
        public const string Driver = "Generic / Text Only", Comment = "Vinyl cutter. Accepts HPGL from cutting programs.";

        public class Queue { public string Name, Port, Comment; }

        /// <summary>The Windows printers on this computer.</summary>
        public static List<Queue> Queues()
        {
            var r = new List<Queue>();
            using (var root = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Print\Printers"))
            {
                if (root == null) return r;
                foreach (var name in root.GetSubKeyNames())
                    using (var k = root.OpenSubKey(name))
                        if (k != null) r.Add(new Queue
                        {
                            Name = k.GetValue("Name") as string ?? name,
                            Port = (k.GetValue("Port") as string ?? "").TrimEnd(':'), Comment = k.GetValue("Description") as string ?? ""
                        });
            }
            return r;
        }

        /// <summary>The USB printer ports the print service knows. Asking also makes it number a newly connected plotter.</summary>
        public static List<string> UsbPorts()
        {
            var r = new List<string>(); int need, count;
            EnumPorts(null, 1, IntPtr.Zero, 0, out need, out count);
            if (need <= 0) return r;
            IntPtr b = Marshal.AllocHGlobal(need);
            try
            {
                if (!EnumPorts(null, 1, b, need, out need, out count)) return r;
                for (int i = 0; i < count; i++)
                {
                    string name = (Marshal.PtrToStringUni(Marshal.ReadIntPtr(b, i * IntPtr.Size)) ?? "").TrimEnd(':');
                    if (Regex.IsMatch(name, @"^USB\d+$", RegexOptions.IgnoreCase)) r.Add(name);
                }
            }
            finally { Marshal.FreeHGlobal(b); }
            return r;
        }

        /// <summary>The port to use when Windows does not say which one belongs to the plotter: the only free one, or null.</summary>
        public static string OnlyFree(IEnumerable<string> ports, ICollection<Queue> queues)
        {
            var free = ports.Where(p => !queues.Any(q => Same(q.Port, p))).ToList();
            return free.Count == 1 ? free[0] : null;
        }

        /// <summary>A printer this program made earlier whose plotter now sits on another port, because it was plugged
        /// into a different USB socket. Null when there is none.</summary>
        public static string Stranded(ICollection<Queue> queues, ICollection<string> portsInUse)
        {
            var q = queues.FirstOrDefault(x => x.Comment == Comment && !portsInUse.Any(p => Same(p, x.Port)));
            return q == null ? null : q.Name;
        }

        static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        /// <summary>Points an existing printer at another port and changes nothing else about it.</summary>
        public static void Move(string name, string port)
        {
            var access = new Defaults { Access = 0xF000C }; // PRINTER_ALL_ACCESS
            IntPtr h;
            if (!OpenPrinter(name, out h, ref access)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try
            {
                int need; const int Port = 3, Security = 12; // places in PRINTER_INFO_2, counted in pointers
                GetPrinter(h, 2, IntPtr.Zero, 0, out need);
                if (need <= 0) throw new Win32Exception(Marshal.GetLastWin32Error());
                IntPtr b = Marshal.AllocHGlobal(need), text = Marshal.StringToHGlobalUni(port);
                try
                {
                    if (!GetPrinter(h, 2, b, need, out need)) throw new Win32Exception(Marshal.GetLastWin32Error());
                    Marshal.WriteIntPtr(b, Port * IntPtr.Size, text);
                    Marshal.WriteIntPtr(b, Security * IntPtr.Size, IntPtr.Zero); // leaves the permissions as they are
                    if (!SetPrinter(h, 2, b, 0)) throw new Win32Exception(Marshal.GetLastWin32Error());
                }
                finally { Marshal.FreeHGlobal(b); Marshal.FreeHGlobal(text); }
            }
            finally { ClosePrinter(h); }
        }

        public static string FreeName(ICollection<string> used)
        {
            string name = "Cutter";
            for (int i = 2; used.Any(u => Same(u, name)); i++) name = "Cutter " + i;
            return name;
        }

        /// <summary>Returns the new printer's name. Never changes a printer that is already there.</summary>
        public static string Add(string port, ICollection<string> used)
        {
            int hr = InstallPrinterDriverFromPackage(null, null, Driver, null, 0); // no path: the driver Windows ships with
            if (hr != 0) throw new Win32Exception(hr, "Windows could not set up its \"" + Driver + "\" driver (code " + hr.ToString("X8") + ")");
            return AddQueue(port, used);
        }

        internal static string AddQueue(string port, ICollection<string> used)
        {
            var p = new Info2
            {
                Name = FreeName(used), Port = port, Driver = Driver, Processor = "WinPrint", Datatype = "RAW",
                Comment = Comment, Attributes = 0x1000 // raw only
            };
            IntPtr h = AddPrinter(null, 2, ref p);
            if (h == IntPtr.Zero) throw new Win32Exception(Marshal.GetLastWin32Error());
            ClosePrinter(h);
            return p.Name;
        }

        /// <summary>Printers this program made, which it may remove.</summary>
        public static List<string> Ours(IEnumerable<Queue> queues) { return queues.Where(q => q.Comment == Comment).Select(q => q.Name).ToList(); }

        public static void Remove(string name)
        {
            var access = new Defaults { Access = 0xF000C }; IntPtr h;
            if (!OpenPrinter(name, out h, ref access)) throw new Win32Exception(Marshal.GetLastWin32Error());
            try { if (!DeletePrinter(h)) throw new Win32Exception(Marshal.GetLastWin32Error()); }
            finally { ClosePrinter(h); }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Info2
        {
            public string Server, Name, Share, Port, Driver, Comment, Location; public IntPtr DevMode;
            public string SepFile, Processor, Datatype, Parameters; public IntPtr Security;
            public int Attributes, Priority, DefaultPriority, StartTime, UntilTime, Status, Jobs, AveragePpm;
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Defaults { public string Datatype; public IntPtr DevMode; public int Access; }
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "EnumPortsW")]
        static extern bool EnumPorts(string server, int level, IntPtr b, int size, out int need, out int count);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "OpenPrinterW")]
        static extern bool OpenPrinter(string name, out IntPtr h, ref Defaults d);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "GetPrinterW")]
        static extern bool GetPrinter(IntPtr h, int level, IntPtr b, int size, out int need);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetPrinterW")]
        static extern bool SetPrinter(IntPtr h, int level, IntPtr info, int command);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, EntryPoint = "InstallPrinterDriverFromPackageW")]
        static extern int InstallPrinterDriverFromPackage(string server, string inf, string driver, string environment, int flags);
        [DllImport("winspool.drv", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "AddPrinterW")]
        static extern IntPtr AddPrinter(string server, int level, ref Info2 info);
        [DllImport("winspool.drv", SetLastError = true)] static extern bool DeletePrinter(IntPtr h);
        [DllImport("winspool.drv", SetLastError = true)] static extern bool ClosePrinter(IntPtr h);
    }
}
