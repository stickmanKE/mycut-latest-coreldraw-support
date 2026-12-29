using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using PlotterLink;

namespace PlotterDriverSetup
{
    /// <summary>Fetches one driver from Microsoft's Windows Update, which carries the chip makers' signed drivers.
    /// Nothing else is downloaded or installed.</summary>
    static class WindowsUpdate
    {
        class Offer { public object Update; public string Title, Hardware; public DateTime Date; }

        /// <summary>Returns the title of what was installed, or null when Microsoft has no driver for this device.</summary>
        public static string Install(string id, Action<string> say, Action<bool> critical, out bool restart)
        {
            restart = false;
            object session = New("Microsoft.Update.Session");
            Set(session, "ClientApplicationID", "PlotterDriverSetup");
            object searcher = Call(session, "CreateUpdateSearcher");
            Set(searcher, "ServerSelection", 2); // Windows Update itself, even where an office server is set up
            say("Asking Windows Update for the driver. This can take a few minutes on a slow connection.");
            const string basic = "IsInstalled=0 and IsHidden=0 and Type='Driver'";
            var offers = Search(searcher, basic, id);
            if (offers.Count == 0)
            {
                // Newer Windows versions list some drivers separately. Older ones do not know this search.
                try { offers = Search(searcher, basic + " and DeploymentAction='OptionalInstallation'", id); }
                catch (COMException) { }
            }
            if (offers.Count == 0) return null;

            // The newest for each half of the driver (FTDI has two).
            var chosen = offers.GroupBy(o => o.Hardware.Split('\\')[0].ToUpperInvariant()).Select(g => g.OrderByDescending(o => o.Date).First()).ToList();
            object list = New("Microsoft.Update.UpdateColl");
            foreach (var o in chosen)
            {
                if (!(bool)Get(o.Update, "EulaAccepted")) Call(o.Update, "AcceptEula");
                Call(list, "Add", o.Update);
            }
            string title = string.Join(", ", chosen.Select(o => o.Title).ToArray());
            say("Downloading " + title);
            object down = Call(session, "CreateUpdateDownloader"); Set(down, "Updates", list);
            Check(Call(down, "Download"), "download");
            say("Installing " + title);
            critical(true);
            try
            {
                object inst = Call(session, "CreateUpdateInstaller"); Set(inst, "Updates", list);
                object result = Call(inst, "Install");
                restart = (bool)Get(result, "RebootRequired");
                Check(result, "install");
            }
            finally { critical(false); }
            return title;
        }

        static List<Offer> Search(object searcher, string criteria, string id)
        {
            var r = new List<Offer>();
            object updates = Get(Call(searcher, "Search", criteria), "Updates");
            int n = (int)Get(updates, "Count");
            for (int i = 0; i < n; i++)
            {
                object u = Get(updates, "Item", i);
                string hw;
                try { hw = Get(u, "DriverHardwareID") as string ?? ""; } catch (Exception) { continue; } // not a driver
                if (Diagnosis.Id(new Device { HardwareId = hw }) != id) continue;
                r.Add(new Offer { Update = u, Hardware = hw, Title = Get(u, "Title") as string ?? "driver", Date = (DateTime)Get(u, "DriverVerDate") });
            }
            return r;
        }

        static void Check(object result, string what)
        {
            int code = (int)Get(result, "ResultCode"); // 2 done, 3 done with errors
            if (code != 2) throw new COMException("Windows Update could not " + what + " the driver", (int)Get(result, "HResult"));
        }

        /// <summary>What to do about a Windows Update error, in plain words.</summary>
        public static string Explain(Exception e)
        {
            var c = e as COMException;
            uint code = c == null ? 0 : (uint)c.ErrorCode;
            string tail = code == 0 ? " (" + e.Message + ")" : " (code " + code.ToString("X8") + ")";
            if (code == 0x80070422) return "Windows Update is switched off on this computer" + tail + ". Open Services, set Windows Update to Manual, and try again.";
            uint hi = code >> 16, lo = code & 0xFFFF;
            // WinINet and WinHTTP errors, and Windows Update's own list of network errors
            if (hi == 0x8007 && lo >= 12000 && lo < 12200 || hi == 0x8024 && lo >= 0x4000 && lo < 0x5000)
                return "Windows Update could not be reached" + tail + ". Check the internet connection and try again.";
            return "Windows Update did not work" + tail + ".";
        }

        // Late bound, so no Microsoft interop file has to be shipped.
        static object New(string progId)
        {
            var t = Type.GetTypeFromProgID(progId);
            if (t == null) throw new InvalidOperationException("Windows Update is not available on this computer");
            return Activator.CreateInstance(t);
        }
        static object Invoke(object o, string name, BindingFlags kind, object[] args)
        {
            try { return o.GetType().InvokeMember(name, kind, null, o, args); }
            catch (TargetInvocationException e) { if (e.InnerException != null) throw e.InnerException; throw; }
        }
        static object Get(object o, string name, params object[] a) { return Invoke(o, name, BindingFlags.GetProperty, a); }
        static object Call(object o, string name, params object[] a) { return Invoke(o, name, BindingFlags.InvokeMethod, a); }
        static void Set(object o, string name, object v) { Invoke(o, name, BindingFlags.SetProperty, new[] { v }); }
    }
}
