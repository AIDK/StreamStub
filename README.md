# StreamStub

StreamStub watches the Twitch streamers you follow and prints a "stub" when one of them goes live. The plan is a receipt-printer slip with the streamer's logo and a QR code that opens the stream.

**Status:** early. The Twitch side works end to end and announcements go to the console. The slip renderer and ESC/POS output are built and tested, but not yet tried on a real printer (none bought yet). Until then slips can be written to files.

## How it works

- A .NET background service polls Twitch every 60 seconds, using the `streams/followed` endpoint, which returns only the followed streamers who are live right now.
- The first poll after startup is a silent baseline, so streams that are already live are not announced.
- A stream is announced when its stream id is new and the streamer has not been seen live in the last 30 minutes. This stops a dropped connection or a restarted stream from producing a second slip.
- A failed poll (network error, timeout, Twitch outage) is logged and skipped. It never changes the tracked state, so an outage cannot cause a flood of repeat announcements.
- Announcements go through an `INotificationSink`. The sinks are `ConsoleSink`, `PrinterSink` and `WebFeedSink` (which feeds the status page).

Authentication uses Twitch's device-code flow with a public client, so there is no client secret. The access token is refreshed automatically, and you only log in again if the refresh token stops working.

## Status page

While StreamStub runs it serves a live status page at <http://127.0.0.1:5080/>. It shows whether the service is listening or having trouble reaching Twitch, when it last checked, who you follow that is live right now (viewers, game, whether a slip was printed), the offline channels dimmed, and a log of go-lives that updates the moment one happens. The console keeps printing as before.

- **Port:** set `Web:Port` in `appsettings.json` (or the `Web__Port` environment variable). The default is 5080.
- **Local only:** it listens on `127.0.0.1`, so other computers on your network cannot open it. There is no login, so do not expose it further.
- **Print slip button:** each live card has a button that prints a slip for that channel on demand (`POST /api/print/{userId}`). It is disabled with a tooltip when no printer is configured. In `File` mode it saves the slip file instead of printing. A manual print updates the card's last-slip time but is not counted as an announcement and adds nothing to the go-live log.
- **Data:** `GET /api/status` (a snapshot), `GET /api/events` (the recent go-live log) and `GET /api/stream` (Server-Sent Events, which the page uses). The followed-channel list and avatars refresh every 10 minutes.

## Dashboard layouts

The gear button in the status page's header switches the layout and, for layouts that have them, the colour palette. The page changes at once and keeps updating, and the browser remembers the choice. `?layout=pop&palette=candy` in the address overrides it for that visit. On 25 December and 1 January every layout puts on a holiday look, keeping the layout and palette you chose. `?theme=xmas`, `?theme=newyear` or `?theme=default` forces one on or off.

The screenshots use made-up channels. Open a layout to see it, and click a thumbnail for the full-size picture.

<!-- To add a layout: copy one of the blocks below and name its screenshots docs/dashboard/<layout>-<palette>.png, <layout>-xmas.png and <layout>-newyear.png. -->

<details>
<summary><b>Classic</b></summary>
<br>

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/dashboard/classic.png" width="260" alt="Classic layout"><br>Everyday</td>
    <td align="center" valign="top"><img src="docs/dashboard/classic-xmas.png" width="260" alt="Classic layout at Christmas"><br>Christmas</td>
    <td align="center" valign="top"><img src="docs/dashboard/classic-newyear.png" width="260" alt="Classic layout at New Year"><br>New Year</td>
  </tr>
</table>

</details>

<details>
<summary><b>Badges (Harbor, Blush, Slate, Sunset)</b></summary>
<br>

Palettes:

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/dashboard/badges-harbor.png" width="200" alt="Badges layout, Harbor palette"><br>Harbor</td>
    <td align="center" valign="top"><img src="docs/dashboard/badges-blush.png" width="200" alt="Badges layout, Blush palette"><br>Blush</td>
    <td align="center" valign="top"><img src="docs/dashboard/badges-slate.png" width="200" alt="Badges layout, Slate palette"><br>Slate</td>
    <td align="center" valign="top"><img src="docs/dashboard/badges-sunset.png" width="200" alt="Badges layout, Sunset palette"><br>Sunset</td>
  </tr>
</table>

Holiday looks:

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/dashboard/badges-xmas.png" width="200" alt="Badges layout at Christmas"><br>Christmas</td>
    <td align="center" valign="top"><img src="docs/dashboard/badges-newyear.png" width="200" alt="Badges layout at New Year"><br>New Year</td>
  </tr>
</table>

</details>

<details>
<summary><b>Pop (Neon, Ember, Mint, Candy)</b></summary>
<br>

Palettes:

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/dashboard/pop-neon.png" width="200" alt="Pop layout, Neon palette"><br>Neon</td>
    <td align="center" valign="top"><img src="docs/dashboard/pop-ember.png" width="200" alt="Pop layout, Ember palette"><br>Ember</td>
    <td align="center" valign="top"><img src="docs/dashboard/pop-mint.png" width="200" alt="Pop layout, Mint palette"><br>Mint</td>
    <td align="center" valign="top"><img src="docs/dashboard/pop-candy.png" width="200" alt="Pop layout, Candy palette"><br>Candy</td>
  </tr>
</table>

Holiday looks:

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/dashboard/pop-xmas.png" width="200" alt="Pop layout at Christmas"><br>Christmas</td>
    <td align="center" valign="top"><img src="docs/dashboard/pop-newyear.png" width="200" alt="Pop layout at New Year"><br>New Year</td>
  </tr>
</table>

</details>

## Requirements

- The [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A Twitch account
- A Twitch application (free, see below)

## Setup

1. Register an application in the [Twitch developer console](https://dev.twitch.tv/console/apps).
   - Set the client type to **Public**.
   - Set the OAuth redirect URL to `http://localhost`. The device-code flow doesn't use it, but the form requires one.
   - Copy the **Client ID**.
2. Store the Client ID in user-secrets, run from the `StreamStub.Worker` folder:

   ```powershell
   cd StreamStub.Worker
   dotnet user-secrets set "Twitch:ClientId" "<your client id>"
   ```

3. Run it:

   ```powershell
   dotnet run
   ```

4. On the first run it logs a Twitch URL and a code. Open the link, enter the code, and approve access. StreamStub requests only the `user:read:follows` scope, which lets it read who you follow.

After that, each streamer who goes live produces a line in the console with their name, the time they started and a link to the stream.

## Printing

The slip is drawn as one 576-pixel-wide image, converted to ESC/POS raster commands, and sent to the printer. Every slip shows the streamer, the game, when they went live and a QR code that opens the stream, but the look is picked at random from several styles, never the same one twice in a row:

### Slip styles

| Style | Look |
| --- | --- |
| `newspaper` | A front page: masthead, "GOES LIVE" headline, article text beside the QR code |
| `ticket` | An admission ticket with a perforated, tear-off stub that carries the QR code |
| `receipt` | A till receipt: monospaced, dashed rules, one line item, a total |
| `boardingpass` | An airline boarding pass: AFK → TTV, flight, gate and seat, with a tear-off QR stub |
| `fortune` | A fortune-cookie slip with a prediction and lucky numbers |
| `comic` | A comic panel: halftone dots, a "LIVE!" burst and a speech bubble |
| `postcard` | "Greetings from Twitch!" with the QR code as the stamp and a postmark |
| `retrotv` | An old CRT television with antenna, dials and a speaker grille; the broadcast is on its screen |

Open a set to see its slips, and click a thumbnail for the full-size picture. On two days a year the everyday styles step aside for a themed set (see `Printer:Seasonal` below), picked at random from that set by the computer's local date.

<details>
<summary><b>Everyday (8 styles)</b></summary>
<br>

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/newspaper.png" width="180" alt="newspaper style"><br><code>newspaper</code></td>
    <td align="center" valign="top"><img src="docs/styles/ticket.png" width="180" alt="ticket style"><br><code>ticket</code></td>
    <td align="center" valign="top"><img src="docs/styles/receipt.png" width="180" alt="receipt style"><br><code>receipt</code></td>
    <td align="center" valign="top"><img src="docs/styles/boardingpass.png" width="180" alt="boarding pass style"><br><code>boardingpass</code></td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/fortune.png" width="180" alt="fortune style"><br><code>fortune</code></td>
    <td align="center" valign="top"><img src="docs/styles/comic.png" width="180" alt="comic style"><br><code>comic</code></td>
    <td align="center" valign="top"><img src="docs/styles/postcard.png" width="180" alt="postcard style"><br><code>postcard</code></td>
    <td align="center" valign="top"><img src="docs/styles/retrotv.png" width="180" alt="retro TV style"><br><code>retrotv</code></td>
  </tr>
</table>

</details>

<details>
<summary><b>Christmas, printed only on 25 December (3 styles)</b></summary>
<br>

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/xmas-tree.png" width="180" alt="Christmas tree style"><br><code>xmas-tree</code></td>
    <td align="center" valign="top"><img src="docs/styles/xmas-card.png" width="180" alt="Christmas card style"><br><code>xmas-card</code></td>
    <td align="center" valign="top"><img src="docs/styles/xmas-gift.png" width="180" alt="Christmas gift style"><br><code>xmas-gift</code></td>
  </tr>
</table>

</details>

<details>
<summary><b>New Year, printed only on 1 January (4 styles)</b></summary>
<br>

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/newyear-fireworks.png" width="180" alt="New Year fireworks style"><br><code>newyear-fireworks</code></td>
    <td align="center" valign="top"><img src="docs/styles/newyear-toast.png" width="180" alt="New Year toast style"><br><code>newyear-toast</code></td>
    <td align="center" valign="top"><img src="docs/styles/newyear-countdown.png" width="180" alt="New Year countdown style"><br><code>newyear-countdown</code></td>
    <td align="center" valign="top"><img src="docs/styles/newyear-confetti.png" width="180" alt="New Year confetti style"><br><code>newyear-confetti</code></td>
  </tr>
</table>

</details>

The images are rendered from a made-up sample slip. To regenerate them after changing a style, render each style with `SlipStyles.All()` and save the bitmaps with `SlipRenderer.SavePng` into `docs/styles`.

### Printer settings

Configure printing in the `Printer` section:

| Setting | Meaning |
| --- | --- |
| `Printer:Mode` | `Spooler` (default), `File` or `None` (console only) |
| `Printer:PrinterName` | `Spooler` mode: the printer's name in Windows (default `ZA-S300M (LAN)`) |
| `Printer:OutputDirectory` | `File` mode: where the `.bin` files go (default `%LOCALAPPDATA%\StreamStub\slips`) |
| `Printer:PreviewDirectory` | Where a PNG of each slip is saved. Defaults to the output directory in `File` mode, and is off in `Spooler` mode unless set. The file name ends in the style used |
| `Printer:Style` | Always use one style (`newspaper`, `ticket`, `receipt`, `boardingpass`, `fortune`, `comic`, `postcard` or `retrotv`; the Christmas styles `xmas-tree`, `xmas-card` and `xmas-gift` and the New Year styles `newyear-fireworks`, `newyear-toast`, `newyear-countdown` and `newyear-confetti` can be pinned too). Empty (default) picks a random one |
| `Printer:Seasonal` | `true` (default) prints only the three Christmas styles, picked at random, on 25 December, and only the four New Year styles on 1 January, by the computer's local date. Set `false` to keep the usual eight on those days |

The defaults in `appsettings.json` match the author's printer. Set `Printer:PrinterName` to your own printer's Windows name, or set `Printer:Mode` to `None` if you have no printer. `Spooler` mode needs Windows.

`Spooler` mode sends raw bytes through the Windows print spooler. Add the printer with the built-in **Generic / Text Only** driver, so Windows does not reformat the data.

### Using a LAN (network) printer

If your printer connects over the network instead of USB:

1. Set the printer's IP address with the manufacturer's utility (keep that utility out of the repo; its `Printer.ini` holds your IP).
2. In Windows, add a printer on a standard TCP/IP port at that IP address, using the **Generic / Text Only** driver.
3. Give the printer a name you will recognise, such as `ZA-S300M (LAN)`.
4. Put that exact Windows printer name in `Printer:PrinterName` in `appsettings.json`.

Try it without waiting for a streamer to go live:

```powershell
cd StreamStub.Worker
$env:Printer__Mode = "File"
dotnet run -- --test-print
```

To use a real channel, so you can scan the QR code, pass a login or a twitch.tv link. If the channel is live, its real name, game and start time are used; if not, you get a sample slip that still points at that channel:

```powershell
dotnet run -- --test-print https://www.twitch.tv/some_channel
```

To look at one particular style, add `--style`:

```powershell
dotnet run -- --test-print --style ticket
```

In `File` mode this writes the raw printer bytes (`.bin`) and a `.png` of the slip to `%LOCALAPPDATA%\StreamStub\slips`, so you can open the picture and see exactly what would print.

## Publishing a standalone copy

On Windows, `.\publish.cmd` builds a self-contained copy in `publish\`, which runs without the .NET SDK. The published program does not read user-secrets by default, so put the Client ID in `StreamStub.Worker\appsettings.Production.json` before publishing:

```json
{ "Twitch": { "ClientId": "<your client id>" } }
```

Git ignores that file, but it is copied into `publish\`, so delete it there before giving the copy to someone else.

## Where things are stored

- **Client ID:** your user-secrets store, or `appsettings.Production.json` for a published copy. It is never written to the repository.
- **Login token:** `%LOCALAPPDATA%\StreamStub\token.json`. It is stored as plain JSON and grants read access to your follow list. Keep it private. Deleting the file makes StreamStub ask you to log in again.

## Tests

```powershell
dotnet test
```

The tests cover the live-state logic (baseline, cooldown, outages), the Twitch API client (paging, de-duplication, headers), token handling, the status store behind the web page and the poller's error handling. They use fake HTTP handlers, so no network or Twitch account is needed.

## Project layout

| Folder | Purpose |
| --- | --- |
| `StreamStub.Worker/TwitchAuth` | Device-code login, token refresh and token storage |
| `StreamStub.Worker/TwitchApi` | Typed client and models for the Twitch Helix API |
| `StreamStub.Worker/Tracking` | `LiveStateTracker`, which decides which streams to announce |
| `StreamStub.Worker/Notifications` | `INotificationSink`, `ConsoleSink`, `PrinterSink` and `CompositeSink` |
| `StreamStub.Worker/Printing` | Slip model and renderer, ESC/POS encoder, file and spooler transports |
| `StreamStub.Worker/Web` | `StatusStore`, the status endpoints and the followed-channels refresher behind the page (served from `wwwroot`; page layouts are in `wwwroot/layouts`) |
| `StreamStub.Worker/Worker.cs` | The polling loop that ties these together |
| `StreamStub.Tests` | xUnit tests |

## Roadmap

- Try the slips on a real receipt printer, then tune the threshold, feed and cut
- Save the tracker's state to disk, so a restart does not forget who was recently live
- Recover automatically when Twitch revokes an access token early
- Move the poll interval and cooldown into configuration
- Fail at startup with a clear message when the Client ID is missing

## Licence

Released under the [MIT licence](LICENSE).
