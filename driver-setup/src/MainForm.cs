using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using PlotterLink;

namespace PlotterDriverSetup
{
    public class MainForm : Form
    {
        public const string Version = "0.1";
        enum Job { None, Driver, Printer, Move }

        readonly ListView list = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, Dock = DockStyle.Fill };
        readonly Label advice = Wrapped(), status = Wrapped();
        readonly ProgressBar bar = new ProgressBar { Style = ProgressBarStyle.Marquee, Dock = DockStyle.Fill, Visible = false };
        readonly Panel barSpace = new Panel { Height = 12, Dock = DockStyle.Fill }; // always there, so the window does not jump
        readonly Button go = Btn("Install driver"), again = Btn("Check again"), folder = Btn("Use a downloaded driver"), maker = Btn("Chip maker's page"),
            save = Btn("Save for offline use"), copy = Btn("Copy report"), undo = Btn("Undo changes");
        readonly StringBuilder log = new StringBuilder();
        readonly Fixer fixer = new Fixer(new Actions());
        List<Finding> findings = new List<Finding>();
        List<CutterPrinter.Queue> queues = new List<CutterPrinter.Queue>();
        List<string> usbPorts = new List<string>(), ours = new List<string>(); // ours: driver packages this program added
        Dictionary<string, string> drivers = new Dictionary<string, string>();
        bool busy; volatile bool critical;

        public bool Ready;

        public MainForm()
        {
            Text = "Plotter driver setup " + Version;
            Font = new Font("Segoe UI", 10f); AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(820, 480); MinimumSize = new Size(600, 420); StartPosition = FormStartPosition.CenterScreen;
            list.Columns.Add("Status", 130); list.Columns.Add("What is connected", 640);
            var main = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill };
            main.Controls.AddRange(new Control[] { go, again, folder, maker, save, copy, undo });
            var top = Wrapped(); top.Text = "Switch the plotter on, connect its USB cable, then choose it below.";
            var page = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Padding = new Padding(12) };
            page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            barSpace.Controls.Add(bar);
            foreach (var c in new Control[] { top, list, advice, main, barSpace, status })
            {
                page.RowStyles.Add(c == list ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
                page.Controls.Add(c);
            }
            Controls.Add(page);

            list.SelectedIndexChanged += delegate { ShowChoice(); };
            go.Click += delegate { Go(); };
            again.Click += delegate { status.Text = ""; Check(); };
            folder.Click += delegate { FromFolder(); };
            maker.Click += delegate { Open(MakerPage(Selected)); };
            save.Click += delegate { SaveOffline(); };
            undo.Click += delegate { UndoChanges(); };
            copy.Click += delegate
            {
                try { Clipboard.SetText(Report()); status.Text = "Report copied. You can paste it into WhatsApp or an email."; }
                catch (Exception e) { status.Text = "Could not copy: " + e.Message; }
            };
            Shown += delegate { Check(); };
            FormClosing += (s, e) =>
            {
                if (!critical) return;
                e.Cancel = true; status.Text = "Windows is installing the driver. Please wait until it finishes.";
            };
            ShowChoice();
        }

        static Label Wrapped() { return new Label { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(3, 6, 3, 6) }; }
        static Button Btn(string t) { return new Button { Text = t, AutoSize = true, Padding = new Padding(6, 2, 6, 2) }; }

        Finding Selected { get { return list.SelectedIndices.Count == 0 ? null : findings[list.SelectedIndices[0]]; } }

        static bool WantsPrinter(Finding f) { return f != null && f.Device != null && f.Device.UsbPrinterPath != null && f.Device.Problem == 0 && f.Device.Queues.Count == 0; }

        string PortOf(Finding f) { return f.Device.UsbPort ?? CutterPrinter.OnlyFree(usbPorts, queues); }

        string OldPrinter()
        {
            return CutterPrinter.Stranded(queues, findings.Where(f => f.Device != null && f.Device.UsbPort != null).Select(f => f.Device.UsbPort).ToList());
        }

        Job JobFor(Finding f)
        {
            if (Fixer.CanFix(f)) return Job.Driver;
            if (!WantsPrinter(f) || PortOf(f) == null) return Job.None;
            return OldPrinter() != null ? Job.Move : Job.Printer;
        }

        void ShowChoice()
        {
            var f = Selected; var job = JobFor(f);
            go.Text = job == Job.Printer ? "Add plotter to Windows" : job == Job.Move ? "Reconnect the printer" : "Install driver";
            go.Enabled = !busy && job != Job.None;
            folder.Enabled = !busy && job == Job.Driver;
            maker.Enabled = MakerPage(f) != null;
            undo.Enabled = !busy && ours.Count + CutterPrinter.Ours(queues).Count > 0;
            again.Enabled = save.Enabled = copy.Enabled = list.Enabled = !busy;
            bar.Visible = busy;
            if (f == null) { advice.Text = findings.Count > 0 ? "Choose a line above to see what to do." : ""; return; }
            switch (job)
            {
                case Job.Driver:
                    advice.Text = (Fixer.IsPlotterChip(f) ? "Press Install driver. " : "If this is your plotter, press Install driver. ")
                        + "It uses the drivers folder beside this program if that has the right one, and Windows Update if not.";
                    break;
                case Job.Printer:
                    advice.Text = "Windows sees this device on " + PortOf(f) + " but has no printer for it. If it is your plotter, press Add plotter to Windows. "
                        + "Cutting programs can then use it as a printer named \"" + CutterPrinter.FreeName(Names()) + "\". No internet is needed.";
                    break;
                case Job.Move:
                    advice.Text = "Your plotter is now on " + PortOf(f) + ", probably because it was plugged into a different USB socket. "
                        + "Press Reconnect the printer to point \"" + OldPrinter() + "\" at it again.";
                    break;
                default:
                    advice.Text = WantsPrinter(f) ? "Windows sees this device but does not say which USB port it is on. Unplug it, plug it back in and press Check again."
                        : f.Device != null && f.Device.Queues.Count > 0 ? "Nothing to install. Windows already has a printer for it: \"" + f.Device.Queues[0] + "\"."
                        : f.Advice;
                    break;
            }
        }

        List<string> Names() { return queues.Select(q => q.Name).ToList(); }

        void Check() { Check(null); }

        // Windows can take seconds to answer when a device is faulty, so ask on another thread.
        void Check(string then)
        {
            Busy(true); if (then == null) status.Text = "Checking...";
            Background(() =>
            {
                var errors = new List<string>(); var ports = new List<string>(); var q = new List<CutterPrinter.Queue>();
                try { ports = CutterPrinter.UsbPorts(); q = CutterPrinter.Queues(); } catch (Exception e) { errors.Add("Windows printers: " + e.Message); }
                var have = new Dictionary<string, string>(); var mine = new List<string>();
                try { have = Undo.Installed(Undo.InfFolder); mine = Undo.StillThere(Undo.Recorded(), have); } catch (Exception e) { errors.Add("installed drivers: " + e.Message); }
                var result = Diagnosis.Explain(Devices.Find(errors));
                Ui(() => { drivers = have; ours = mine; Busy(false); ShowFindings(result, ports, q, errors, then); });
            });
        }

        internal void ShowFindings(List<Finding> result, List<string> ports, List<CutterPrinter.Queue> q, List<string> errors, string then)
        {
            findings = result; usbPorts = ports; queues = q;
            Ready = Fixer.PlotterReady(findings);
            list.Items.Clear();
            foreach (var f in findings) list.Items.Add(new ListViewItem(new[] { State(f), f.Title }));
            status.Text = errors.Count > 0 ? "Part of the check failed: " + string.Join("; ", errors.ToArray()) : then ?? "";
            int first = findings.FindIndex(Fixer.IsPlotterChip);
            if (first < 0) first = findings.FindIndex(f => JobFor(f) == Job.Printer || JobFor(f) == Job.Move);
            if (findings.Count > 0) list.Items[Math.Max(first, 0)].Selected = true;
            ShowChoice();
            if (findings.Count == 0 && errors.Count == 0)
                advice.Text = "Windows sees no plotter. Check that it is switched on. Try another USB cable, because some only carry power, and plug it straight into the computer without a hub.";
        }

        static string State(Finding f)
        {
            return Fixer.CanFix(f) ? "Needs a driver" : WantsPrinter(f) ? "Not set up" : f.Level == Level.Ready ? "Ready" : f.Level == Level.Problem ? "Needs fixing" : "Note";
        }

        void Go()
        {
            var f = Selected; var job = JobFor(f);
            if (job == Job.Driver) { Install(f, new[] { DriversFolder }, true); return; }
            if (job == Job.None) return;
            string port = PortOf(f), old = OldPrinter(); var names = Names();
            if (job == Job.Printer && MessageBox.Show(this, "This adds a Windows printer for:\n\n" + f.Title + "\n\nContinue only if this is your plotter, not an ordinary printer.",
                "Add plotter to Windows", MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK) return;
            Work("Setting up the printer...", () =>
            {
                if (job == Job.Move) { CutterPrinter.Move(old, port); return "Done. \"" + old + "\" now uses " + port + "."; }
                string name = CutterPrinter.Add(port, names);
                return "Done. Choose the printer \"" + name + "\" or the port " + port + " in your cutting program.";
            });
        }

        void Install(Finding f, IEnumerable<string> folders, bool online)
        {
            Work("Starting...", () =>
            {
                var before = Undo.Installed(Undo.InfFolder);
                try { return fixer.Fix(f.Device, folders, online, s => Ui(() => status.Text = s), c => critical = c).Text; }
                finally { Undo.Record(Undo.Added(before, Undo.Installed(Undo.InfFolder))); }
            });
        }

        void FromFolder()
        {
            var f = Selected;
            using (var d = new FolderBrowserDialog { Description = "Choose the folder with the extracted driver. A zip file has to be extracted first." })
                if (d.ShowDialog(this) == DialogResult.OK) Install(f, new[] { d.SelectedPath }, false);
        }

        void UndoChanges()
        {
            var printers = CutterPrinter.Ours(queues); var packages = ours.ToList();
            string what = string.Join("\n", printers.Select(p => "Printer \"" + p + "\"").Concat(packages.Select(p => "Driver " + p)).ToArray());
            if (MessageBox.Show(this, "This removes what this program added to Windows:\n\n" + what + "\n\nAnything that was there before stays.",
                "Undo changes", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
            Work("Removing...", () =>
            {
                critical = true;
                foreach (var p in printers) CutterPrinter.Remove(p);
                foreach (var p in packages) Undo.RemoveDriver(p);
                return "Removed. Unplug the plotter and plug it back in to start fresh.";
            });
        }

        void SaveOffline()
        {
            string target;
            using (var d = new FolderBrowserDialog { Description = "Choose a USB stick or folder. This program and the plotter drivers on this computer will be copied there." })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                target = Path.Combine(d.SelectedPath, "PlotterDriverSetup");
            }
            Work("Copying...", () =>
            {
                Directory.CreateDirectory(target);
                string self = Assembly.GetExecutingAssembly().Location, copyTo = Path.Combine(target, "PlotterDriverSetup.exe");
                if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(copyTo), StringComparison.OrdinalIgnoreCase)) File.Copy(self, copyTo, true);
                var saved = Packages.SaveInstalled(Path.Combine(target, "drivers"));
                return saved.Count == 0
                    ? "Copied this program only. This computer has no COM port drivers for plotters yet. Install one first, then save again. Plotters on a USB printer port do not need one."
                    : "Saved this program and " + saved.Count + (saved.Count == 1 ? " driver" : " drivers") + " to " + target + ". Open it on the other computer; no internet is needed.";
            });
        }

        void Work(string first, Func<string> job)
        {
            Busy(true); status.Text = first;
            Background(() =>
            {
                string text;
                try { text = job(); } catch (Exception e) { text = "That did not work: " + e.Message; }
                critical = false;
                Ui(() => { log.AppendLine(DateTime.Now.ToString("HH:mm:ss") + "  " + text); Check(text); });
            });
        }

        void Busy(bool on) { busy = on; ShowChoice(); }

        static string DriversFolder { get { return Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "drivers"); } }

        static string MakerPage(Finding f)
        {
            string id = f == null || f.Device == null ? "" : Diagnosis.Id(f.Device);
            switch (id.Length < 4 ? "" : id.Substring(0, 4))
            {
                case "0403": return "https://ftdichip.com/drivers/vcp-drivers/";
                case "1A86": case "4348": return "https://www.wch-ic.com/downloads/CH341SER_ZIP.html";
                case "10C4": return "https://www.silabs.com/developer-tools/usb-to-uart-bridge-vcp-drivers";
                case "067B": return "https://www.prolific.com.tw/";
                default: return null;
            }
        }

        void Open(string page)
        {
            if (page == null) return;
            try { Process.Start(page); } catch (Exception e) { status.Text = "Could not open " + page + ": " + e.Message; }
        }

        public string Report()
        {
            var r = new StringBuilder();
            r.AppendLine("Plotter driver setup " + Version + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            r.AppendLine(Environment.OSVersion + (Environment.Is64BitOperatingSystem ? " 64-bit" : " 32-bit")).AppendLine();
            foreach (var f in findings) r.AppendLine("[" + State(f) + "] " + f.Title).AppendLine("    " + f.Technical);
            if (findings.Count == 0) r.AppendLine("No plotter connection found.");
            r.AppendLine("USB printer ports: " + (usbPorts.Count == 0 ? "none" : string.Join(", ", usbPorts.ToArray())));
            r.AppendLine("Printers on USB ports: " + List(queues.Where(q => q.Port.StartsWith("USB", StringComparison.OrdinalIgnoreCase)).Select(q => q.Name + " on " + q.Port)));
            r.AppendLine("COM port drivers in Windows: " + List(drivers.Keys.Select(Describe)));
            r.AppendLine("Added by this program: " + List(CutterPrinter.Ours(queues).Concat(ours)));
            return r.AppendLine().Append(log).ToString();
        }

        static string List(IEnumerable<string> items) { string s = string.Join(", ", items.ToArray()); return s == "" ? "none" : s; }

        static string Describe(string oem)
        {
            string text = Packages.Read(Path.Combine(Undo.InfFolder, oem));
            var id = Regex.Match(text, "VID_([0-9A-F]{4})&PID_([0-9A-F]{4})", RegexOptions.IgnoreCase); var v = Regex.Match(text, @"DriverVer\s*=\s*([^\r\n;]+)", RegexOptions.IgnoreCase);
            return oem + " (" + id.Groups[1].Value + ":" + id.Groups[2].Value + ", " + v.Groups[1].Value.Trim() + ")";
        }

        static void Background(ThreadStart work) { new Thread(work) { IsBackground = true }.Start(); }
        void Ui(MethodInvoker a) { try { BeginInvoke(a); } catch (InvalidOperationException) { /* closed meanwhile */ } }
    }

    static class Program
    {
        /// <summary>Exit code 0: a USB plotter connection works. 1: none does yet.</summary>
        [STAThread]
        static int Main()
        {
            Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            var f = new MainForm(); Application.Run(f);
            return f.Ready ? 0 : 1;
        }
    }
}
