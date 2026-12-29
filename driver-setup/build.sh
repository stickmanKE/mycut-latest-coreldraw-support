#!/bin/sh
# Builds the driver setup, its tests and the zip people download. Needs mono-mcs, x86_64-w64-mingw32-windres and Python 3.
set -e
cd "$(dirname "$0")"; out=${1:-/tmp/driver-setup-build}; mkdir -p "$out"
(cd src && x86_64-w64-mingw32-windres --preprocessor=cat -O res app.rc "$out/app.res")
# Compile against Microsoft's .NET 4.0 reference files. Mono's own keep some types in other files, and a program built on them can fail on Windows.
ref=${NET40_REF:-/tmp/net40-ref}
if [ ! -f "$ref/build/.NETFramework/v4.0/mscorlib.dll" ]; then
  mkdir -p "$ref"
  curl -sSfL -o "$ref/ref.zip" https://api.nuget.org/v3-flatcontainer/microsoft.netframework.referenceassemblies.net40/1.0.3/microsoft.netframework.referenceassemblies.net40.1.0.3.nupkg
  python3 -m zipfile -e "$ref/ref.zip" "$ref"
fi
F="$ref/build/.NETFramework/v4.0"
R="-noconfig -nostdlib -r:$F/mscorlib.dll -r:$F/System.dll -r:$F/System.Core.dll -r:$F/System.Drawing.dll -r:$F/System.Windows.Forms.dll"; L=../connection-checker/src/PlotterLink
mcs -target:winexe -platform:anycpu -optimize -win32res:"$out/app.res" $R -out:"$out/PlotterDriverSetup.exe" $L/*.cs src/*.cs
mcs $R -main:Tests -out:"$out/Tests.exe" $L/*.cs src/*.cs tests/Tests.cs
mcs $R -main:Demo -out:"$out/Demo.exe" $L/*.cs src/*.cs tests/Demo.cs
python3 - "$out" <<'PY'
import sys, zipfile
out = sys.argv[1]
def text(p): return open(p, encoding='utf-8').read().replace('\n', '\r\n')
with zipfile.ZipFile(out + '/PlotterDriverSetup.zip', 'w', zipfile.ZIP_DEFLATED) as z:
    z.write(out + '/PlotterDriverSetup.exe', 'PlotterDriverSetup.exe')
    z.writestr('README.txt', text('../docs/install-drivers.md'))
    z.writestr('LICENSE.txt', text('../LICENSE'))
PY
