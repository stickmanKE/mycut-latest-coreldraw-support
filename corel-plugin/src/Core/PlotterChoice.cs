using System;
using System.Collections.Generic;
using System.Linq;
using PlotterLink;

namespace CutterPlugin
{
    /// <summary>Decides which entry of the plotter list is chosen when the window opens.</summary>
    static class PlotterChoice
    {
        /// <summary>A COM port that is part of the computer. It accepts data with nothing plugged in, so a send that
        /// "worked" says nothing about whether a plotter is there.</summary>
        public static bool IsBuiltIn(PortInfo p, IEnumerable<Device> devices)
        {
            if (p.Kind != PortKind.Serial) return false;
            var d = devices.FirstOrDefault(x => string.Equals(x.ComPort, p.Address, StringComparison.OrdinalIgnoreCase));
            return d != null && Diagnosis.IsBuiltIn(d);
        }

        /// <summary>The remembered plotter, or null. A USB plotter gets a new address in another USB socket,
        /// so the same model counts when there is only one.</summary>
        public static PortInfo Remembered(string key, IList<PortInfo> list)
        {
            if (string.IsNullOrEmpty(key)) return null;
            var same = list.FirstOrDefault(p => p.Key == key);
            if (same != null) return same;
            string model = Model(key);
            var alike = model == null ? new List<PortInfo>() : list.Where(p => Model(p.Key) == model).ToList();
            return alike.Count == 1 ? alike[0] : null;
        }

        // "UsbPrinter|\\?\usb#vid_1a86&pid_7584#5&1c..." gives "USBPRINTER|\\?\USB#VID_1A86&PID_7584"
        static string Model(string key)
        {
            string[] parts = key.Split('#');
            return key.StartsWith(PortKind.UsbPrinter + "|") && parts.Length > 2 ? (parts[0] + "#" + parts[1]).ToUpperInvariant() : null;
        }
    }
}
