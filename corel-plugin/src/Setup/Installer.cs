using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CutterPlugin.Setup
{
    public class CorelInstall
    {
        public string ProgramsDir; public Version Version;
        public string AddonDir { get { return Path.Combine(ProgramsDir, "Addons", "CutterPlugin"); } }
        public bool Installed { get { return File.Exists(Path.Combine(AddonDir, "CutterPlugin.dll")); } }
        public override string ToString()
        {
            string suite = Path.GetDirectoryName(ProgramsDir), name = Path.GetFileName(suite);
            if (name.All(char.IsDigit)) name = Path.GetFileName(Path.GetDirectoryName(suite));
            return name + "  (version " + Version.ToString(2) + ")" + (Installed ? "  - plugin installed" : "");
        }
    }

    public static class Installer
    {
        public const int FirstSupported = 17; // CorelDRAW X7, the first version that loads add-ons this way
        static readonly string[] Files = { "CutterPlugin.dll", "CutterSend.exe", "AppUI.xslt", "UserUI.xslt" };

        /// <summary>Looks for CorelDRW.exe itself, so new versions are found without a list of version numbers.</summary>
        public static List<CorelInstall> Find(IEnumerable<string> roots, Func<string, Version> versionOf)
        {
            var r = new List<CorelInstall>();
            foreach (string root in roots.Where(Directory.Exists).Distinct())
                // "Corel\\CorelDRAW Graphics Suite X7", but newer ones use "Corel\\CorelDRAW Graphics Suite\\26"
                foreach (string suite in Directory.GetDirectories(root).SelectMany(d => new[] { d }.Concat(SubFolders(d))))
                    foreach (string sub in new[] { "Programs64", "Programs" })
                    {
                        string exe = Path.Combine(suite, sub, "CorelDRW.exe");
                        if (!File.Exists(exe)) continue;
                        Version v = versionOf(exe);
                        if (v.Major >= FirstSupported) r.Add(new CorelInstall { ProgramsDir = Path.Combine(suite, sub), Version = v });
                    }
            return r.OrderByDescending(i => i.Version).ToList();
        }

        static string[] SubFolders(string d)
        {
            try { return Directory.GetDirectories(d); } catch (UnauthorizedAccessException) { return new string[0]; }
        }

        public static List<CorelInstall> Find()
        {
            var roots = new[] { Environment.GetEnvironmentVariable("ProgramW6432"), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) }
                .Where(p => !string.IsNullOrEmpty(p)).Select(p => Path.Combine(p, "Corel"));
            return Find(roots, FileVersion);
        }

        public static Version FileVersion(string exe)
        {
            var f = FileVersionInfo.GetVersionInfo(exe);
            return new Version(f.FileMajorPart, f.FileMinorPart);
        }

        /// <summary>
        /// Replaces all files or none. The plugin and the cutter window talk to each other, so a mix of
        /// versions does not work. A file that is in use can still be renamed, which is what this relies on.
        /// </summary>
        public static void Install(CorelInstall c)
        {
            Directory.CreateDirectory(c.AddonDir);
            foreach (string old in Directory.GetFiles(c.AddonDir, "*.old")) TryDelete(old);
            string mark = "." + Guid.NewGuid().ToString("N");
            var swapped = new List<string>();
            try
            {
                foreach (string f in Files)
                    using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(f))
                    using (var o = File.Create(Path.Combine(c.AddonDir, f + mark + ".new"))) s.CopyTo(o);
                foreach (string f in Files)
                {
                    string target = Path.Combine(c.AddonDir, f);
                    if (File.Exists(target)) File.Move(target, target + mark + ".old");
                    swapped.Add(target);
                    File.Move(target + mark + ".new", target);
                }
                File.WriteAllBytes(Path.Combine(c.AddonDir, "CorelDrw.addon"), new byte[0]); // tells CorelDRAW to load the folder
                Version want = Assembly.GetExecutingAssembly().GetName().Version;
                foreach (string f in Files.Take(2))
                    if (AssemblyName.GetAssemblyName(Path.Combine(c.AddonDir, f)).Version != want) throw new IOException(f + " was not updated.");
            }
            catch (Exception)
            {
                foreach (string target in swapped)
                {
                    if (!File.Exists(target + mark + ".old")) continue;
                    TryDelete(target);
                    File.Move(target + mark + ".old", target);
                }
                throw;
            }
            finally
            {
                foreach (string f in Directory.GetFiles(c.AddonDir, "*" + mark + ".*")) TryDelete(f);
            }
        }

        static void TryDelete(string f)
        {
            try { File.Delete(f); }
            catch (IOException) { } catch (UnauthorizedAccessException) { } // still in use; the next install clears it
        }

        public static void Remove(CorelInstall c)
        {
            foreach (string f in Files.Concat(new[] { "CorelDrw.addon" })) File.Delete(Path.Combine(c.AddonDir, f));
            foreach (string old in Directory.GetFiles(c.AddonDir, "*.old")) TryDelete(old);
            if (!Directory.EnumerateFileSystemEntries(c.AddonDir).Any()) Directory.Delete(c.AddonDir);
        }
    }
}
