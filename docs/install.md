# Install the CorelDRAW cutter plugin

> **Test version.** One tester reports clean cuts from CorelDRAW 2025 on an EXTREME ECT1200: the 10 mm test square and a simple shape. Text, detailed designs, other plotters and other CorelDRAW versions have not been tested yet, so use scrap vinyl first.

## Before you start

- Windows 10 or 11.
- CorelDRAW Graphics Suite X7 or newer. CorelDRAW Standard does not support plugins.
- A vinyl cutter that accepts HPGL, connected by USB or a serial cable.
- Your plotter's driver. This plugin does not install one. The separate [driver setup](https://github.com/stickmanKE/mycut-latest-coreldraw-support/blob/main/docs/install-drivers.md) can help. If the plotter uses a USB printer port, install its printer driver on that port, usually `USB001`. If it uses a COM port, install its USB serial driver if Windows has not done so already.

## Install

1. Download `CutterPluginSetup.zip` from the [Releases page](https://github.com/stickmanKE/mycut-latest-coreldraw-support/releases) and extract it.
2. Save your work and close CorelDRAW.
3. Run `CutterPluginSetup.exe`. Windows may warn you because the file is not signed. If you downloaded it from the page above, choose **More info**, then **Run anyway**.
4. Tick your CorelDRAW version and press **Install**. If it is not listed, press **Not listed?** and find `CorelDRW.exe`.
5. Start CorelDRAW. The **Cut** button is on the standard toolbar, and the panel is under **Window > Dockers > Cutter**.

If neither appears, export any custom toolbars, then hold **F8** while CorelDRAW starts. This resets your workspace.

## Your first cut

1. Switch the plotter on and plug it in.
2. Select a design in CorelDRAW and press **Cut**.
3. Choose your plotter. Not sure which one it is? Unplug it, press **Refresh**, and see which entry disappears.
4. Put scrap vinyl in the plotter and press **Test square**. Measure the square: it should be 10 mm on each side.
5. Press **Trace area** with your design open. The blade stays up and goes round the edge of the whole job, copies included, so you can see if the vinyl is big enough.
6. If the square is right, check the size and preview of your design, then press **Cut now**. The preview shows the design as it lies on the vinyl: left to right is across the vinyl, and top to bottom is along the roll.

## If something goes wrong

| Problem | Try this |
| --- | --- |
| The plotter is not in the list | Use a short USB cable without a hub, switch the plotter off and on, then press **Refresh**. If Windows shows no printer for a USB plotter, install the plotter's printer driver on its USB port, such as `USB001`, then choose that port in the plugin. |
| The plugin says no plotter answered on a COM port | That port probably belongs to the computer. Choose your plotter in the list. If your plotter is on a 9-pin serial cable, choose **Yes** to send anyway, then press **It cut: remember this port** when it works. |
| Nothing moves on a COM port | Try 38400 baud instead of 9600, then try **Hardware (RTS/CTS)** flow control. |
| A design is too wide for the vinyl | Set **Rotate** to 90, so that its long side runs along the roll. |
| The design comes out back to front | Turn **Mirror** off. It is only for heat transfer vinyl. |
| Corners are rounded | Turn **Blade offset** on, unless your plotter already has its own offset setting. |
| Shapes do not close fully | Turn **Overcut** on. |
| The same line is cut twice | Look for a copy of the shape underneath, and delete it. |

To remove the plugin, close CorelDRAW, run the setup again and press **Remove**.

Still stuck? [Open an issue](https://github.com/stickmanKE/mycut-latest-coreldraw-support/issues) with your CorelDRAW version, plotter model and a screenshot.
