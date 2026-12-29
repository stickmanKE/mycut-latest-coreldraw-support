using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace PlotterDriverSetup
{
    /// <summary>Driver packages on disk: an INF file with the signed files it names beside it.</summary>
    public static class Packages
    {
        // The makers of the USB serial chips found in plotters and serial cables.
        static readonly string[] Makers = { "0403", "1A86", "4348", "10C4", "067B" };

        /// <summary>INF files under folder that name this USB ID, those for the USB device itself first.</summary>
        public static List<string> Matching(string folder, string id)
        {
            var usb = new List<string>(); var second = new List<string>();
            if (id.Length != 9 || !Directory.Exists(folder)) return usb;
            string wanted = "VID_" + id.Substring(0, 4) + "&PID_" + id.Substring(5);
            foreach (var inf in Infs(folder))
            {
                string text = Read(inf);
                if (Regex.IsMatch(text, @"USB\\" + wanted + @"(?![0-9A-F])", RegexOptions.IgnoreCase)) usb.Add(inf);
                else if (Regex.IsMatch(text, wanted + @"(?![0-9A-F])", RegexOptions.IgnoreCase)) second.Add(inf); // FTDI's COM port half
            }
            return usb.Concat(second).ToList();
        }

        static IEnumerable<string> Infs(string folder)
        {
            var found = new List<string>(); var todo = new Stack<string>(); todo.Push(folder);
            while (todo.Count > 0)
            {
                string f = todo.Pop();
                try
                {
                    found.AddRange(Directory.GetFiles(f).Where(p => p.EndsWith(".inf", StringComparison.OrdinalIgnoreCase)));
                    foreach (var d in Directory.GetDirectories(f)) todo.Push(d);
                }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
            }
            found.Sort(StringComparer.OrdinalIgnoreCase);
            return found;
        }

        internal static string Read(string inf)
        {
            try { return File.ReadAllText(inf, Encoding.Default); } // notices UTF-16 and UTF-8 marks by itself
            catch (IOException) { return ""; }
            catch (UnauthorizedAccessException) { return ""; }
        }

        /// <summary>True for a COM port driver from one of the chip makers.</summary>
        public static bool IsPlotterDriver(string infText)
        {
            var c = Regex.Match(infText, @"^\s*Class\s*=\s*""?(\w+)", RegexOptions.IgnoreCase | RegexOptions.Multiline);
            string cls = c.Success ? c.Groups[1].Value.ToUpperInvariant() : "";
            return (cls == "PORTS" || cls == "USB")
                && Regex.IsMatch(infText, "VID_(" + string.Join("|", Makers) + ")&PID_", RegexOptions.IgnoreCase);
        }

        /// <summary>Copies the plotter drivers this computer already has into target. Returns the package names.</summary>
        public static List<string> SaveInstalled(string target)
        {
            var saved = new List<string>();
            foreach (var inf in Directory.GetFiles(Undo.InfFolder, "oem*.inf"))
            {
                if (!IsPlotterDriver(Read(inf))) continue;
                var path = new StringBuilder(1024); int need;
                if (!SetupGetInfDriverStoreLocation(inf, IntPtr.Zero, null, path, path.Capacity, out need)) continue;
                string package = Path.GetDirectoryName(path.ToString());
                CopyTree(package, Path.Combine(target, Path.GetFileName(package)));
                saved.Add(Path.GetFileName(path.ToString()));
            }
            return saved;
        }

        public static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (var f in Directory.GetFiles(from))
                if (!f.EndsWith(".pnf", StringComparison.OrdinalIgnoreCase)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); // PNF is Windows' own cache
            foreach (var d in Directory.GetDirectories(from)) CopyTree(d, Path.Combine(to, Path.GetFileName(d)));
        }

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupGetInfDriverStoreLocationW")]
        static extern bool SetupGetInfDriverStoreLocation(string inf, IntPtr platform, string locale, StringBuilder path, int size, out int need);
    }
}
