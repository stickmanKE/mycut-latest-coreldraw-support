# MyCut latest CorelDRAW support

Cut straight from CorelDRAW to your vinyl cutter. Select a design, press **Cut**, check the size and send it to the plotter. It works offline, with no file to export first.

> This is an independent project. It is not made by, affiliated with or endorsed by MYCut or Corel, and it contains no MYCut code.

**Status: early test build.** It loads in CorelDRAW 2025 and exports designs at the right size. It has cut the 10 mm test square on one plotter, an EXTREME ECT1200. A full design has not been confirmed yet, so try scrap vinyl first.

## What's in here

- [`corel-plugin`](corel-plugin): adds a Cut button to CorelDRAW X7 and newer, and a cutter window that sends the design to the plotter. The window also opens PLT files without CorelDRAW.
- [`connection-checker`](connection-checker): a small Windows tool that finds the plotter, says what is missing and cuts a 10 mm test square.

## What you need

- Windows with .NET Framework 4.7.2 or newer for the plugin.
- CorelDRAW X7 or newer. CorelDRAW Standard does not support plugins.
- A plotter that accepts HPGL, connected through a USB printer port or a COM port.

Some plotters also need the Windows driver for their USB chip. The app does not install drivers.

## Install

Follow the [install guide](docs/install.md). Downloads are on the [Releases page](https://github.com/stickmanKE/mycut-latest-coreldraw-support/releases) once a version is published. To build the installer yourself, see the [plugin instructions](corel-plugin/README.md).

## License

[MIT](LICENSE): free to use, change and share. Two files are based on other work, see [third-party notices](THIRD-PARTY-NOTICES.md).
