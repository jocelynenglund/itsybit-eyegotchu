#!/usr/bin/env bash
# Build the Windows zip (works on Linux): publish/windows/eyegotchu-<version>-windows.zip
# Plain files, not an installer or one self-unpacking exe: a virus scanner flagged the installer (docs/decisions.md).
set -euo pipefail
umask 022
cd "$(dirname "$0")"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/EyeGotchu/EyeGotchu.csproj)
zip="publish/windows/eyegotchu-$version-windows.zip"
rm -rf publish/windows && mkdir -p "publish/windows"
dotnet publish src/EyeGotchu -c Release -r win-x64 --self-contained -p:DebugType=none -o "publish/windows/Eye Gotchu" --nologo -v quiet
find publish/windows -name '*.pdb' -delete
python3 -c 'import shutil,sys; shutil.make_archive(sys.argv[1][:-4], "zip", "publish/windows", "Eye Gotchu")' "$zip"
ls -lh "$zip"
