#!/usr/bin/env bash
# Agent driver for StreamStub on Linux. Usage: driver.sh setup | slip [style] | all | service | test
# The script finds the repo root itself, so it can be run from anywhere.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/../../.." && pwd)"
OUT="${SLIPS_DIR:-/tmp/streamstub-slips}"
BIN="$ROOT/StreamStub.Worker/bin/Debug/net10.0"
TBIN="$ROOT/StreamStub.Tests/bin/Debug/net10.0"
SKIA_VER=4.159.0   # keep in step with the SkiaSharp version in StreamStub.Worker.csproj

setup() {
  command -v dotnet >/dev/null || { apt-get update -qq && apt-get install -y -qq dotnet-sdk-10.0; }
  (cd "$ROOT" && dotnet build 2>&1 | tail -4)
  # The csproj only ships Windows/macOS Skia natives; borrow the Linux one without touching the csproj.
  if [ ! -f "$BIN/libSkiaSharp.so" ]; then
    t=$(mktemp -d)
    curl -sSLf -o "$t/s.zip" "https://api.nuget.org/v3-flatcontainer/skiasharp.nativeassets.linux.nodependencies/$SKIA_VER/skiasharp.nativeassets.linux.nodependencies.$SKIA_VER.nupkg"
    unzip -oq "$t/s.zip" 'runtimes/linux-x64/native/libSkiaSharp.so' -d "$t"
    cp "$t/runtimes/linux-x64/native/libSkiaSharp.so" "$BIN/"
  fi
  cp "$BIN/libSkiaSharp.so" "$TBIN/"   # the renderer tests load Skia too
}

slip() { # one test slip through the real sink pipeline (File mode), no Twitch needed
  mkdir -p "$OUT"
  (cd "$ROOT/StreamStub.Worker" && Printer__Mode=File Printer__OutputDirectory="$OUT" \
    dotnet run --no-build -- --test-print ${1:+--style "$1"})
}

case "${1:-}" in
  setup) setup ;;
  slip) slip "${2:-}"; ls -la "$OUT" ;;
  all) rm -rf "$OUT"; for s in newspaper ticket receipt boardingpass fortune comic postcard retrotv xmas-tree xmas-card xmas-gift newyear-fireworks newyear-toast newyear-countdown newyear-confetti aloft-islands aloft-storybook aloft-chart aloft-nightfall aloft-wanderer aloft-balloon aloft-whale aloft-lighthouse aloft-bottle aloft-cuckoo aloft-angler aloft-ship aloft-notice aloft-express; do slip $s; done; ls -la "$OUT" ;;
  service) cd "$ROOT/StreamStub.Worker" && { timeout 20 dotnet run --no-build 2>&1 | head -12 || true; } ;;
  test) cd "$ROOT" && dotnet test 2>&1 | tail -6 ;;
  *) echo "usage: $0 setup|slip [style]|all|service|test"; exit 2 ;;
esac
