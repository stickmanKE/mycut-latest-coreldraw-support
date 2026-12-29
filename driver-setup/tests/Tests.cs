using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using PlotterLink;
using PlotterDriverSetup;

static class Tests
{
    static int bad, count;
    static void Is(bool ok, string what) { count++; if (!ok) { bad++; Console.WriteLine("FAIL " + what); } }
    static Device Ch(int problem) { return new Device { InstanceId = @"USB\VID_1A86&PID_7523\5&1", Problem = problem, Name = "USB2.0-Serial" }; }
    static Device ChOk() { return new Device { InstanceId = @"USB\VID_1A86&PID_7523\5&1", Class = "Ports", ComPort = "COM5" }; }
    static Finding One(Device d) { return Diagnosis.Explain(new[] { d }).First(); }

    static int Main()
    {
        string dir = Path.Combine(Path.GetTempPath(), "drv-" + Guid.NewGuid().ToString("N")), none = Path.Combine(dir, "none");
        Directory.CreateDirectory(Path.Combine(dir, "ch")); Directory.CreateDirectory(Path.Combine(dir, "ftdi"));
        string ch = Path.Combine(dir, "ch", "CH341SER.INF"), bus = Path.Combine(dir, "ftdi", "zbus.inf"), port = Path.Combine(dir, "ftdi", "aport.inf");
        File.WriteAllText(ch, "[Version]\r\nClass=Ports\r\n[M]\r\n%a%=b, USB\\VID_1A86&PID_7523\r\n%a%=b, USB\\VID_1A86&PID_5523\r\n");
        File.WriteAllText(bus, "[Version]\r\nClass = USB\r\n%x%=y,USB\\VID_0403&PID_6001\r\n", Encoding.Unicode);
        File.WriteAllText(port, "[Version]\r\nClass=Ports\r\n%x%=y,FTDIBUS\\COMPORT&VID_0403&PID_6001\r\n");
        try
        {
            // packages
            Is(Packages.Matching(dir, "1A86:7523").SequenceEqual(new[] { ch }), "CH340 package found");
            Is(Packages.Matching(dir, "0403:6001").SequenceEqual(new[] { bus, port }), "FTDI bus half first, UTF-16 read");
            Is(Packages.Matching(dir, "10C4:EA60").Count == 0 && Packages.Matching(none, "1A86:7523").Count == 0 && Packages.Matching(dir, "").Count == 0, "no wrong package");
            Is(Packages.IsPlotterDriver(File.ReadAllText(ch)) && !Packages.IsPlotterDriver("Class=Mouse\nUSB\\VID_1A86&PID_1111") && !Packages.IsPlotterDriver("Class=Ports\nUSB\\VID_2341&PID_0043"), "only plotter chips saved");
            string copy = Path.Combine(dir, "copy"); File.WriteAllText(Path.Combine(dir, "ftdi", "zbus.PNF"), "");
            Packages.CopyTree(Path.Combine(dir, "ftdi"), copy);
            Is(File.Exists(Path.Combine(copy, "zbus.inf")) && !File.Exists(Path.Combine(copy, "zbus.PNF")), "copy without cache files");

            // what can be fixed
            Is(Fixer.CanFix(One(Ch(28))) && Fixer.IsPlotterChip(One(Ch(28))), "missing driver");
            Is(!Fixer.CanFix(One(Ch(43))) && !Fixer.CanFix(One(Ch(22))) && !Fixer.CanFix(One(ChOk())), "cable, disabled and working");
            Is(!Fixer.CanFix(One(new Device { InstanceId = @"USB\VID_067B&PID_2303\1", Problem = 10 })), "rejected Prolific");
            Is(Fixer.CanFix(One(new Device { InstanceId = @"USB\VID_0403&PID_6001\1", Service = "FTDIBUS" })), "half FTDI");
            var other = new Device { InstanceId = @"USB\VID_1234&PID_0001\1", Problem = 28, Name = "Gadget" };
            Is(Fixer.CanFix(One(other)) && !Fixer.IsPlotterChip(One(other)), "unknown device can be tried");
            Is(Fixer.PlotterReady(Diagnosis.Explain(new[] { ChOk(), other })) && !Fixer.PlotterReady(Diagnosis.Explain(new[] { ChOk(), new Device { InstanceId = @"USB\VID_0403&PID_6001\1", Problem = 28 } }))
                && !Fixer.PlotterReady(Diagnosis.Explain(new[] { new Device { InstanceId = @"ACPI\PNP0501\1", Class = "Ports", ComPort = "COM1" } })), "exit code");

            // fixing
            var now = new List<Device> { Ch(28) }; var did = new List<string>(); bool inCritical = false;
            var a = new Actions { WaitMs = 5, Find = () => now };
            a.InstallInf = p => { if (!inCritical) did.Add("not guarded"); did.Add(Path.GetFileName(p)); now = new List<Device> { ChOk() }; return false; };
            a.Online = (id, s, c) => { did.Add("online " + id); now = new List<Device> { ChOk() }; return Tuple.Create("wch.cn", false); };
            Func<string, bool, Outcome> fix = (f, online) => { did.Clear(); now = new List<Device> { Ch(28) }; return new Fixer(a).Fix(now[0], new[] { f }, online, s => { }, c => inCritical = c); };
            var o = fix(dir, true); Is(o.Ready && !inCritical && did.SequenceEqual(new[] { "CH341SER.INF" }) && o.Text.Contains("COM5"), "folder first, no internet used");
            o = fix(none, true); Is(o.Ready && did.SequenceEqual(new[] { "online 1A86:7523" }), "Windows Update when no folder");
            o = fix(none, false); Is(!o.Ready && did.Count == 0 && o.Text.Contains("no driver"), "chosen folder without driver");
            a.InstallInf = p => { throw new Win32Exception(unchecked((int)0xE0000247)); };
            o = fix(dir, true); Is(o.Ready && did.Count == 1, "bad package falls back to Windows Update");
            o = fix(dir, false); Is(!o.Ready && !inCritical && o.Text.Contains("signature"), "bad signature explained");
            a.Online = (id, s, c) => Tuple.Create((string)null, false);
            o = fix(none, true); Is(!o.Ready && o.Text.Contains("no driver for this device"), "nothing at Microsoft");
            a.Online = (id, s, c) => { throw new COMException("x", unchecked((int)0x8024402C)); };
            o = fix(none, true); Is(!o.Ready && o.Text.Contains("internet") && o.Text.Contains("8024402C"), "offline explained");
            a.Online = (id, s, c) => { throw new COMException("x", unchecked((int)0x80070422)); };
            Is(fix(none, true).Text.Contains("switched off"), "updates switched off");
            a.Online = (id, s, c) => Tuple.Create("t", true);
            o = fix(none, true); Is(!o.Ready && o.Restart && o.Text.Contains("Restart"), "restart");
            int rounds = 0; a.Online = (id, s, c) => { if (++rounds == 2) now = new List<Device> { ChOk() }; return Tuple.Create("t", false); };
            Is(fix(none, true).Ready && rounds == 2, "second half on second round");

            // printer
            Is(CutterPrinter.FreeName(new string[0]) == "Cutter" && CutterPrinter.FreeName(new[] { "cutter", "Cutter 2" }) == "Cutter 3", "printer name");
            var q = new List<CutterPrinter.Queue> { new CutterPrinter.Queue { Name = "Cutter", Port = "USB001", Comment = CutterPrinter.Comment }, new CutterPrinter.Queue { Name = "Office", Port = "USB003", Comment = "" } };
            Is(CutterPrinter.Stranded(q, new[] { "USB002" }) == "Cutter" && CutterPrinter.Stranded(q, new[] { "usb001" }) == null, "moved plotter keeps its printer");
            q.RemoveAt(0); Is(CutterPrinter.Stranded(q, new string[0]) == null, "other printers are never moved");
            Is(CutterPrinter.OnlyFree(new[] { "USB003", "USB004" }, q) == "USB004" && CutterPrinter.OnlyFree(new[] { "USB001", "USB004" }, q) == null, "port only when certain");
            q.Add(new CutterPrinter.Queue { Name = "Cutter", Port = "USB001", Comment = CutterPrinter.Comment });
            Is(CutterPrinter.Ours(q).SequenceEqual(new[] { "Cutter" }), "only our printers can be removed");

            // undo
            string win = Path.Combine(dir, "win"); Directory.CreateDirectory(win);
            File.Copy(ch, Path.Combine(win, "oem3.inf")); File.WriteAllText(Path.Combine(win, "oem4.inf"), "Class=Mouse"); File.Copy(ch, Path.Combine(win, "usbser.inf"));
            var before = Undo.Installed(win); File.Copy(port, Path.Combine(win, "oem7.inf")); var after = Undo.Installed(win); var added = Undo.Added(before, after);
            Is(before.Keys.SequenceEqual(new[] { "oem3.inf" }) && added.Keys.SequenceEqual(new[] { "oem7.inf" }), "only new drivers recorded");
            Is(Undo.StillThere(added, after).SequenceEqual(new[] { "oem7.inf" }), "recorded driver found again");
            File.Copy(bus, Path.Combine(win, "oem7.inf"), true); Is(Undo.StillThere(added, Undo.Installed(win)).Count == 0, "reused number is left alone");
        }
        finally { Directory.Delete(dir, true); }
        Console.WriteLine((count - bad) + " of " + count + " passed");
        return bad == 0 ? 0 : 1;
    }
}
