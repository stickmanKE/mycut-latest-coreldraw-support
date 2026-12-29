using System; using System.Collections.Generic; using System.Windows.Forms; using PlotterLink; using PlotterDriverSetup;
// Opens the real window with made-up devices.
static class Demo
{
    [STAThread] static void Main(string[] a)
    {
        var d = new List<Device> {
            new Device { InstanceId = @"USB\VID_0483&PID_5720\1", UsbPrinterPath = "x", UsbPort = "USB001", PrinterId = "Example Cutter" },
            new Device { InstanceId = @"USB\VID_04B8&PID_0202\1", UsbPrinterPath = "y", UsbPort = "USB003", PrinterId = "Office Printer", Queues = { "Office" } } };
        if (a.Length > 0) d.Add(new Device { InstanceId = @"USB\VID_1A86&PID_7523\5", Problem = 28, Name = "USB2.0-Serial" });
        var f = new MainForm(); var t = new Timer { Interval = 2500 };
        t.Tick += delegate { t.Stop(); f.ShowFindings(Diagnosis.Explain(d), new List<string> { "USB001", "USB003" }, new List<CutterPrinter.Queue>(), new List<string>(), null); };
        f.Shown += delegate { t.Start(); }; Application.Run(f);
    }
}
