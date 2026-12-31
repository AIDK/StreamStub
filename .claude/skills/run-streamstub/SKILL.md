---
name: run-streamstub
description: Build, run, test and screenshot StreamStub (.NET 10 Twitch live-notifier that prints receipt slips). Use to run the service, render a test slip PNG, or run the tests on Linux.
---

StreamStub is a .NET 10 Worker Service. It polls Twitch and sends a slip to `INotificationSink`s. Twitch needs a login that can't be done in the container, so the agent path is the `--test-print` mode. It runs a sample slip through the real renderer, ESC/POS encoder and file transport, and writes a `.bin` and a `.png`. Driver: `.claude/skills/run-streamstub/driver.sh`. Paths below are relative to the repo root.

## Agent path

```bash
.claude/skills/run-streamstub/driver.sh setup        # once per container (SDK, build, Linux Skia native)
.claude/skills/run-streamstub/driver.sh slip ticket  # one slip; styles: newspaper ticket receipt boardingpass fortune xmas-tree xmas-card xmas-gift newyear-fireworks newyear-toast newyear-countdown newyear-confetti aloft-islands aloft-storybook aloft-chart aloft-nightfall aloft-wanderer aloft-balloon aloft-whale aloft-lighthouse aloft-bottle aloft-cuckoo aloft-angler aloft-ship aloft-notice aloft-express (add -xmas or -newyear for hats)
.claude/skills/run-streamstub/driver.sh all          # every style
.claude/skills/run-streamstub/driver.sh test         # dotnet test (all tests pass)
.claude/skills/run-streamstub/driver.sh service      # real service for 20s (see gotchas)
```

Slips land in `/tmp/streamstub-slips` (override with `SLIPS_DIR`). The `*-<style>.png` is the screenshot: open it with the Read tool. The `.bin` is the raw printer bytes. A slip run logs `Printed <style> slip for Some Streamer`.

## Gotchas

- `setup` installs the SDK with `apt-get install dotnet-sdk-10.0`. `dot.net/v1/dotnet-install.sh` is blocked by the proxy (builds.dotnet.microsoft.com, 403). The apt SDK is 10.0.116, which `global.json` accepts through `rollForward: latestFeature`.
- The csproj references only `SkiaSharp`, which ships Windows and macOS natives. On Linux every slip fails with `DllNotFoundException: libSkiaSharp`, and 74 of the 170 tests fail. `setup` downloads `SkiaSharp.NativeAssets.Linux.NoDependencies` (same version as the csproj) from api.nuget.org and copies `libSkiaSharp.so` into the Worker and Tests bin folders. The csproj is left unchanged. A `dotnet clean` or a SkiaSharp version bump needs `setup` again.
- `slip` and `all` use `dotnet run --no-build`, so run `setup` (or `dotnet build`) after code changes.
- Plain `dotnet run` with no Client ID logs one error and does not poll; the status page shows "Setup needed". With a Client ID set, the container still cannot reach id.twitch.tv (proxy 403), so the login flow and polling cannot be driven here.
- `Printer:Mode` is `None` by default, so the service prints to the console only. `File` mode (used by the driver) is set with env vars `Printer__Mode=File` and `Printer__OutputDirectory=...`. `Spooler` mode needs Windows.
- Slip fonts fall back to the container's DejaVu fonts, so text may look a little different from Windows.

## Human path

On Windows, `cd StreamStub.Worker`, `dotnet user-secrets set "Twitch:ClientId" "<id>"`, then `dotnet run`. It prints a device-code URL to approve in a browser. Not usable headless.
