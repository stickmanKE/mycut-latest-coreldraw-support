# Plotter driver setup

A Windows program that gets an HPGL plotter working whatever its brand. User guide: [install-drivers.md](../docs/install-drivers.md).

- **USB printer port plotters:** adds a printer named "Cutter" on the plotter's own port, with the "Generic / Text Only" driver that Windows ships and raw data, so HPGL passes through unchanged.
- **COM port plotters:** installs the chip maker's signed driver (FTDI, CH340/CH341, CP210x, Prolific) from a `drivers` folder beside the program, then from Windows Update.

It contains no driver files. FTDI's licence does not allow bundling, and we found no permission from the other makers.

Shares [`PlotterLink`](../connection-checker/src/PlotterLink) with the connection checker and the CorelDRAW plugin. Exit code 0 means a USB plotter connection works, 1 means none does yet.

Build on Linux with `./build.sh [output folder]`, then run `mono Tests.exe` there. `Demo.exe` opens the window with made-up devices. The first build downloads Microsoft's .NET 4.0 reference files.

One tester reports that it works on a Windows PC that already had plotter drivers. Not yet run on a fresh PC.
