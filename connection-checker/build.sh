#!/bin/sh
# Builds the checker and its tests on Linux. Needs mono-mcs and x86_64-w64-mingw32-windres.
set -e
cd "$(dirname "$0")"; out=${1:-/tmp/plotter-build}; mkdir -p "$out"
(cd src/Checker && x86_64-w64-mingw32-windres --preprocessor=cat -O res app.rc "$out/app.res")
# Compile against Microsoft's .NET 4.0 reference files. Mono's own keep some types in other files, and a program built on them can fail on Windows.
ref=${NET40_REF:-/tmp/net40-ref}
if [ ! -f "$ref/build/.NETFramework/v4.0/mscorlib.dll" ]; then
  mkdir -p "$ref"
  curl -sSfL -o "$ref/ref.zip" https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net40/1.0.3/microsoft.netframework.referenceassemblies.net40.1.0.3.nupkg
  python3 -m zipfile -e "$ref/ref.zip" "$ref"
fi
F="$ref/build/.NETFramework/v4.0"
R="-noconfig -nostdlib -r:$F/mscorlib.dll -r:$F/System.dll -r:$F/System.Core.dll -r:$F/System.Drawing.dll -r:$F/System.Windows.Forms.dll"
mcs -target:winexe -platform:anycpu -optimize -win32res:"$out/app.res" $R -out:"$out/PlotterChecker.exe" src/PlotterLink/*.cs src/Checker/*.cs
mcs $R -main:Tests -out:"$out/Tests.exe" src/PlotterLink/*.cs src/Checker/*.cs tests/Tests.cs
mcs $R -main:Demo -out:"$out/Demo.exe" src/PlotterLink/*.cs src/Checker/*.cs tests/Demo.cs
