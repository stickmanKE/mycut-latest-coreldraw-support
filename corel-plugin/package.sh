#!/bin/sh
# Builds CutterPluginSetup.zip, the file users download. Needs the .NET SDK 8 and Python 3.
set -e
cd "$(dirname "$0")"
dotnet build src/Setup -c Release
python3 - "$@" <<'PY'
import sys, zipfile
out = sys.argv[1] if len(sys.argv) > 1 else 'CutterPluginSetup.zip'
def text(p): return open(p, encoding='utf-8').read().replace('\n', '\r\n')
with zipfile.ZipFile(out, 'w', zipfile.ZIP_DEFLATED) as z:
    z.write('src/Setup/bin/Release/net472/CutterPluginSetup.exe', 'CutterPluginSetup.exe')
    z.writestr('INSTALL.txt', text('../docs/install.md'))
    z.writestr('LICENSE.txt', text('../LICENSE'))
    z.writestr('THIRD-PARTY-NOTICES.txt', text('../THIRD-PARTY-NOTICES.md'))
print('Wrote', out)
PY
