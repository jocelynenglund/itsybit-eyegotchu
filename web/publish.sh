#!/usr/bin/env bash
# Put the web version on https://apps.itsybit.se/eyegotchu/web/ . Files are stamped so browsers never keep an old copy.
set -euo pipefail
cd "$(dirname "$0")"
npm test --silent
v=$(git rev-parse --short HEAD); out=../publish/web
rm -rf "$out"; mkdir -p ../publish; cp -r src "$out"
sed -i -E "s#(src|href)=\"(js/app\.js|style\.css)\"#\1=\"\2?v=$v\"#" "$out/index.html"
sed -i -E "s#'(\./timer\.js|js/worker\.js)'#'\1?v=$v'#" "$out/js/app.js"
printf '{"sha":"%s"}\n' "$(git rev-parse HEAD)" > "$out/version.json"
[ "${1:-}" = "--upload" ] || exit 0
set -a; . ~/.secrets/ftp.env; set +a
for f in icon.svg style.css js/timer.js js/worker.js js/app.js version.json index.html; do
  printf 'user = "%s:%s"\n' "$FTP_USERNAME" "$FTP_PASSWORD" |
    curl -sS --ssl --ftp-create-dirs -K - -T "$out/$f" "ftp://${FTP_SERVER#ftp://}/apps/eyegotchu/web/$f" && echo "uploaded $f"
done
