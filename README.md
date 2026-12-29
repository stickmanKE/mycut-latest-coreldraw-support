# MyCut latest CorelDRAW support

Cut straight from CorelDRAW to your vinyl cutter. Select a design, press **Cut**, check the size and send it to the plotter. It works offline, with no file to export first.

> This is an independent project. It is not made by, affiliated with or endorsed by MYCut or Corel, and it contains no MYCut code.

**Status: test version.** One tester reports clean cuts from CorelDRAW 2025 on an EXTREME ECT1200: the 10 mm test square and a simple shape. Text, detailed designs, other plotters and other CorelDRAW versions have not been tested yet, so use scrap vinyl first. One tester reports that the driver setup works on a PC that already had plotter drivers. It has not been tested on a fresh PC yet.

## What's in here

- [`corel-plugin`](corel-plugin): adds a Cut button to CorelDRAW X7 and newer, and a cutter window that sends the design to the plotter. The window also opens PLT files without CorelDRAW.
- [`connection-checker`](connection-checker): a small Windows tool that finds the plotter, says what is missing and cuts a 10 mm test square.
- [`driver-setup`](driver-setup): sets up the Windows printer or driver a plotter needs, with or without internet.

## What you need

- Windows with .NET Framework 4.7.2 or newer for the plugin.
- CorelDRAW X7 or newer. CorelDRAW Standard does not support plugins.
- A plotter that accepts HPGL, connected through a USB printer port or a COM port.

If Windows shows no printer or COM port for your plotter, use the [driver setup](docs/install-drivers.md).

## Install

Follow the [install guide](docs/install.md). Downloads are on the [Releases page](https://github.com/stickmanKE/mycut-latest-coreldraw-support/releases). To build the installer yourself, see the [plugin instructions](corel-plugin/README.md).

## License

[MIT](LICENSE): free to use, change and share. Two files are based on other work, see [third-party notices](THIRD-PARTY-NOTICES.md).
