# Set up your plotter's driver

> **Test version.** One tester reports that it works on a PC that already had plotter drivers. It has not been tested on a fresh PC yet. Tell us what happens on yours.

Use this when Windows shows no printer or no COM port for your plotter. If your cutting program already reaches the plotter, you do not need it.

1. Download `PlotterDriverSetup.zip` from the [Releases page](https://github.com/stickmanKE/mycut-latest-coreldraw-support/releases) and extract it.
2. Switch the plotter on and connect its USB cable.
3. Run `PlotterDriverSetup.exe` and allow it to make changes. Windows may warn you because the file is not signed. If you downloaded it from the page above, choose **More info**, then **Run anyway**.
4. Choose your plotter in the list. Not sure which one it is? Unplug it, press **Check again**, and see which line disappears.
5. Press the first button. It changes to fit your plotter:

| Button | What it does | Internet |
| --- | --- | --- |
| **Add plotter to Windows** | For plotters on a USB printer port. Adds a printer named "Cutter" on the right port, using a driver that is already part of Windows. | Not needed |
| **Reconnect the printer** | Points "Cutter" at the plotter again after you plugged it into a different USB socket. | Not needed |
| **Install driver** | For plotters that use a COM port. Gets the chip maker's signed driver from Windows Update. | Needed, unless you saved the driver first |

## Without internet

1. On a computer with internet, connect the plotter and install its driver as above.
2. Press **Save for offline use** and choose a USB stick. This copies the program and the plotter drivers on that computer.
3. Run `PlotterDriverSetup.exe` from the stick on the other computer. Both computers need the same type of Windows (64-bit or 32-bit).

You can also download the driver from the chip maker, extract it, and press **Use a downloaded driver**.

## Undo

**Undo changes** removes the printers and drivers this program added, and nothing that was there before. Removing a driver needs Windows 10 or 11.

## Which plotters

HPGL plotters and cutters that connect as a USB printer, or through an FTDI, CH340, CH341, CP210x or Prolific chip. The program looks at the chip, not the brand. Older Prolific chips and copies do not work on Windows 11; use a USB to serial cable with an FTDI chip instead.

This program contains no driver files from other companies. Drivers come from Windows, Windows Update or the chip maker.

Still stuck? Press **Copy report** and paste it into [an issue](https://github.com/stickmanKE/mycut-latest-coreldraw-support/issues) with your plotter model.
