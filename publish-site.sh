#!/usr/bin/env bash
# Build the downloads and the page into publish/site. With --upload, put them on https://apps.itsybit.se/eyegotchu/
set -euo pipefail
cd "$(dirname "$0")"
out=publish/site
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' src/EyeGotchu/EyeGotchu.csproj)
rm -rf shots
SHOTS=$PWD/shots dotnet test --nologo -v quiet
./build-linux.sh
./package-windows.sh
win=eyegotchu-$version-windows.zip
rm -rf "$out" publish/eyegotchu && mkdir -p "$out" publish/eyegotchu
cp publish/linux-x64/EyeGotchu install.sh icon.svg publish/eyegotchu/
tar -C publish --owner=0 --group=0 --numeric-owner -czf "$out/eyegotchu-linux-x64.tar.gz" eyegotchu
cp icon.svg "publish/windows/$win" "$out/"
for t in Sea Mountains Plain; do cp "shots/$t-away.png" "$out/${t,,}.png"; done
mb() { echo $(( ($(stat -c %s "$1") + 500000) / 1000000 )); }
sum() { sha256sum "$1" | cut -d' ' -f1; }
sed -e "s/@VERSION@/$version/g" \
  -e "s/@LINSIZE@/$(mb "$out/eyegotchu-linux-x64.tar.gz")/" \
  -e "s/@LINSUM@/$(sum "$out/eyegotchu-linux-x64.tar.gz")/" \
  -e "s/@WINSIZE@/$(mb "$out/$win")/" \
  -e "s/@WINSUM@/$(sum "$out/$win")/" \
  site/index.html > "$out/index.html"
ls -lh "$out"
[ "${1:-}" = "--upload" ] || exit 0

# The page goes last, so it never names files that aren't there yet.
set -a; . ~/.secrets/ftp.env; set +a
up() { printf 'user = "%s:%s"\n' "$FTP_USERNAME" "$FTP_PASSWORD" |
  curl -sS --ssl --ftp-create-dirs -K - -T "$out/$1" "ftp://${FTP_SERVER#ftp://}/apps/eyegotchu/$1" && echo "uploaded $1"; }
up eyegotchu-linux-x64.tar.gz & b=$!
up "$win" & c=$!
for f in icon.svg sea.png mountains.png plain.png; do up "$f"; done
wait $b; wait $c
up index.html
