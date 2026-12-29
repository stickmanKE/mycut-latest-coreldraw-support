using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace PlotterDriverSetup
{
    /// <summary>Remembers which driver packages this program added, so only those can be removed again.</summary>
    public static class Undo
    {
        const string Key = @"SOFTWARE\PlotterDriverSetup";

        public static string InfFolder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "INF"); } }

        /// <summary>Plotter driver packages in Windows now: file name (oem12.inf) to a fingerprint of its text.</summary>
        public static Dictionary<string, string> Installed(string folder)
        {
            var r = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var inf in Directory.GetFiles(folder, "oem*.inf"))
                if (Packages.IsPlotterDriver(Packages.Read(inf)))
                    using (var sha = new SHA1Managed()) r[Path.GetFileName(inf)] = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(inf)));
            return r;
        }

        /// <summary>What is in b and not, or not the same, in a.</summary>
        public static Dictionary<string, string> Added(Dictionary<string, string> a, Dictionary<string, string> b)
        {
            return b.Where(p => !a.ContainsValue(p.Value)).ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Recorded packages that are still there unchanged. Windows reuses the oem numbers, so the text must match too.</summary>
        public static List<string> StillThere(Dictionary<string, string> recorded, Dictionary<string, string> now)
        {
            return recorded.Where(p => now.ContainsKey(p.Key) && now[p.Key] == p.Value).Select(p => p.Key).ToList();
        }

        public static void Record(Dictionary<string, string> added)
        {
            if (added.Count == 0) return;
            using (var k = Registry.LocalMachine.CreateSubKey(Key)) foreach (var p in added) k.SetValue(p.Key, p.Value);
        }

        public static Dictionary<string, string> Recorded()
        {
            using (var k = Registry.LocalMachine.OpenSubKey(Key))
                return k == null ? new Dictionary<string, string>() : k.GetValueNames().ToDictionary(n => n, n => k.GetValue(n) as string ?? "", StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Removes one package and takes it off any device using it. Needs Windows 10 or newer.</summary>
        public static void RemoveDriver(string oem)
        {
            string tool = Path.Combine(Environment.SystemDirectory, "pnputil.exe");
            using (var p = Process.Start(new ProcessStartInfo(tool, "/delete-driver " + oem + " /uninstall") { UseShellExecute = false, CreateNoWindow = true }))
            {
                p.WaitForExit();
                if (p.ExitCode != 0 && p.ExitCode != 3010) throw new InvalidOperationException("Windows could not remove the driver " + oem + " (code " + p.ExitCode + ").");
            }
            using (var k = Registry.LocalMachine.OpenSubKey(Key, true)) if (k != null) k.DeleteValue(oem, false);
        }
    }
}
