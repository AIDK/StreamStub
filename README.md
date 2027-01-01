# StreamStub

StreamStub watches the Twitch streamers you follow and prints a "stub" when one of them goes live. The plan is a receipt-printer slip with the streamer's logo and a QR code that opens the stream.

**Status:** early. The Twitch side works end to end and announcements go to the console. The slip renderer and ESC/POS output are built and tested, but not yet tried on a real printer (none bought yet). Until then slips can be written to files.

## How it works

- A .NET background service polls Twitch every 60 seconds, using the `streams/followed` endpoint, which returns only the followed streamers who are live right now.
- The first poll after startup is a silent baseline, so streams that are already live are not announced.
- A stream is announced when its stream id is new and the streamer has not been seen live in the last 30 minutes. This stops a dropped connection or a restarted stream from producing a second slip.
- A failed poll (network error, timeout, Twitch outage) is logged and skipped. It never changes the tracked state, so an outage cannot cause a flood of repeat announcements.
- Announcements go through an `INotificationSink`. The sinks are `ConsoleSink`, `PrinterSink` and `WebFeedSink` (which feeds the status page).

Authentication uses Twitch's device-code flow with a public client, so there is no client secret. You log in once, and the access token is then refreshed automatically. If Twitch revokes a token early, StreamStub refreshes it and retries. If the refresh token stops working, StreamStub does not wait for a new login by itself: the error tells you to delete `token.json`, and the next check shows a new login code.

## Status page

While StreamStub runs it serves a live status page at <http://127.0.0.1:5080/>. It shows whether the service is listening or having trouble reaching Twitch, when it last checked, who you follow that is live right now (viewers, game, whether a slip was printed), the offline channels dimmed, and a log of go-lives that updates the moment one happens. The console keeps printing as before.

- **Port:** set `Web:Port` in `appsettings.json` (or the `Web__Port` environment variable). The default is 5080.
- **Local only:** it listens on `127.0.0.1`, so other computers on your network cannot open it. There is no login, so do not expose it further.
- **Print slip button:** each live card has a button that prints a slip for that channel on demand (`POST /api/print/{userId}`). It is disabled with a tooltip when no printer is configured. In `File` mode it saves the slip file instead of printing. A manual print updates the card's last-slip time but is not counted as an announcement and adds nothing to the go-live log.
- **Data:** `GET /api/status` (a snapshot), `GET /api/events` (the recent go-live log) and `GET /api/stream` (Server-Sent Events, which the page uses). The followed-channel list and avatars refresh every 10 minutes.

## Dashboard layouts

The gear button in the status page's header switches the layout and, for layouts that have them, the colour palette. The page changes at once and keeps updating, and the browser remembers the choice. `?layout=pop&palette=candy` in the address overrides it for that visit. Every layout switches to a Christmas look on 25 December and a New Year look on 1 January by itself, keeping the layout and palette you chose. To see them on any other day, add `?theme=xmas` or `?theme=newyear` to the address (`?theme=default` turns a holiday look off).

The screenshots use made-up channels. Click one for the full-size picture.

### Classic

The default layout.

<img src="docs/dashboard/classic.png" width="500" alt="Classic layout">

### Badges

Shown in the Blush palette. Harbor, Slate and Sunset are also available, and Badges has its own Christmas and New Year looks.

<img src="docs/dashboard/badges-blush.png" width="500" alt="Badges layout, Blush palette">

### Pop

Shown in the Candy palette. Neon, Ember and Mint are also available, and Pop has its own Christmas and New Year looks.

<img src="docs/dashboard/pop-candy.png" width="500" alt="Pop layout, Candy palette">

### Desktop

A Windows XP style desktop: live streamers are app windows, offline channels are desktop icons, and the taskbar shows the printer and the clock. It has one colour scheme, plus its own Christmas and New Year looks.

<img src="docs/dashboard/desktop.png" width="500" alt="Desktop layout">

### Nostromo

A sci-fi ship console: the channels are on a CRT screen, side monitors show the counts and the printer, and each live channel is a blip on the motion scanner beside the keyboard. The screen comes in Green (shown) and Night, switchable with the buttons on the console (`?palette=night` in the address). The drawn keys go down as you type, but no key does anything. Nostromo has its own Christmas and New Year looks.

<img src="docs/dashboard/nostromo.png" width="500" alt="Nostromo layout, Green screen">

### Aloft

Painted floating islands: each live streamer is a little wanderer on their own island, the printer has an island in the middle, and offline channels wait as tiles under the clouds. Click anyone to open a storybook with the stream details and the Print slip button. Shown in the Sundown sky. Wildwood and Nightfall are also available, and Aloft has its own Christmas and New Year looks, with snow or fireworks over the sky you chose and holiday hats on the wanderers. While Aloft is your layout, the printed slips match it too, unless you turn that off (see [Aloft slips](#aloft-slips)).

<img src="docs/dashboard/aloft.png" width="500" alt="Aloft layout, Sundown sky">

There are twelve wanderers: the raincoat frog, fox courier, walking kettle, mushroom, owl scholar, bucket knight, star cat, lantern ghost, cactus gardener, penguin postie, deep diver and hedgehog baker. Each streamer's wanderer comes from their login, so it stays the same on the page and on their slips.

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

If the Client ID is missing, StreamStub says so once, in the console and on the status page, and does not contact Twitch until you set it and restart.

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

### Aloft slips

Choose the Aloft layout on the status page and only these fourteen styles are printed. Choose any other layout and the styles above come back.

To keep the Aloft layout but print the usual slips, turn off **Print Aloft slips** under the gear button. The switch is only there while Aloft is the layout, is on by default, and is remembered after a restart. While it is off, the everyday styles are printed, and the Christmas and New Year sets on their days.

With the switch on, on 25 December and 1 January the wanderers wear Santa or party hats, instead of the Christmas and New Year sets taking over.

| Style | Look |
| --- | --- |
| `aloft-islands` | The dashboard's scene: the streamer's wanderer on their own floating island |
| `aloft-storybook` | A storybook page that tells the go-live as a tale |
| `aloft-chart` | A sky chart with a dotted course from the printer's island to the streamer's |
| `aloft-nightfall` | White on black, with the wanderer in a pool of light |
| `aloft-wanderer` | A collectible card of the wanderer |
| `aloft-balloon` | The wanderer in a hot air balloon, with the QR code as cargo |
| `aloft-whale` | The wanderer riding a starry whale across the clouds |
| `aloft-lighthouse` | The wanderer as the lamp of a lighthouse, with the time and day in its beams and the QR code as a window |
| `aloft-bottle` | A floating island in a corked bottle, with the name on the label |
| `aloft-cuckoo` | A cuckoo clock with the wanderer at the door, hands that show the start time and the QR code as the pendulum |
| `aloft-angler` | The wanderer fishing off the edge of the island, with the QR code on the catch |
| `aloft-ship` | A sailing ship on the clouds, with the name on the hull and the QR code on the mainsail |
| `aloft-notice` | A notice from a quest board, with the channel link on tear-off strips |
| `aloft-express` | A steam train on a viaduct, printed sideways along the paper |

<details>
<summary><b>Aloft, printed only while that layout is chosen (14 styles, plus holiday hats)</b></summary>
<br>

<table>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/aloft-islands.png" width="180" alt="Aloft islands style"><br><code>aloft-islands</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-storybook.png" width="180" alt="Aloft storybook style"><br><code>aloft-storybook</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-chart.png" width="180" alt="Aloft sky chart style"><br><code>aloft-chart</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-nightfall.png" width="180" alt="Aloft nightfall style"><br><code>aloft-nightfall</code></td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/aloft-wanderer.png" width="180" alt="Aloft wanderer card style"><br><code>aloft-wanderer</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-balloon.png" width="180" alt="Aloft balloon style"><br><code>aloft-balloon</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-whale.png" width="180" alt="Aloft sky whale style"><br><code>aloft-whale</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-lighthouse.png" width="180" alt="Aloft lighthouse style"><br><code>aloft-lighthouse</code></td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/aloft-bottle.png" width="180" alt="Aloft bottle style"><br><code>aloft-bottle</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-cuckoo.png" width="180" alt="Aloft cuckoo clock style"><br><code>aloft-cuckoo</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-angler.png" width="180" alt="Aloft cloud angler style"><br><code>aloft-angler</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-ship.png" width="180" alt="Aloft sky ship style"><br><code>aloft-ship</code></td>
  </tr>
  <tr>
    <td align="center" valign="top"><img src="docs/styles/aloft-notice.png" width="180" alt="Aloft quest notice style"><br><code>aloft-notice</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-express.png" width="180" alt="Aloft sky express style, printed sideways"><br><code>aloft-express</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-wanderer-xmas.png" width="180" alt="Aloft wanderer card with a Santa hat"><br><code>aloft-wanderer-xmas</code></td>
    <td align="center" valign="top"><img src="docs/styles/aloft-islands-newyear.png" width="180" alt="Aloft islands with a party hat"><br><code>aloft-islands-newyear</code></td>
  </tr>
</table>

</details>

The page tells StreamStub which layout you picked, and StreamStub remembers it. So automatic prints match your last choice even with no browser open or after a restart. A `?layout=` in the address is only a look and does not change the slips. The wanderer is the one the streamer has on the dashboard, except when the page swaps one because two live streamers would share it.

The images are rendered from made-up sample slips. To regenerate them after changing a style, render the styles in `SlipStyles` and save the bitmaps with `SlipRenderer.SavePng` into `docs/styles`.

### Printer settings

Configure printing in the `Printer` section:

| Setting | Meaning |
| --- | --- |
| `Printer:Mode` | `Spooler` (default), `File` or `None` (console only) |
| `Printer:PrinterName` | `Spooler` mode: the printer's name in Windows (default `ZA-S300M (LAN)`) |
| `Printer:OutputDirectory` | `File` mode: where the `.bin` files go (default `%LOCALAPPDATA%\StreamStub\slips`) |
| `Printer:PreviewDirectory` | Where a PNG of each slip is saved. Defaults to the output directory in `File` mode, and is off in `Spooler` mode unless set. The file name ends in the style used |
| `Printer:Style` | Always use one style (`newspaper`, `ticket`, `receipt`, `boardingpass`, `fortune`, `comic`, `postcard` or `retrotv`; the Christmas styles `xmas-tree`, `xmas-card` and `xmas-gift` and the New Year styles `newyear-fireworks`, `newyear-toast`, `newyear-countdown` and `newyear-confetti` can be pinned too, and so can the Aloft styles, with `-xmas` or `-newyear` added for the hats). A pinned style is used whatever the dashboard layout. Empty (default) picks a random one |
| `Printer:Seasonal` | `true` (default) prints only the three Christmas styles, picked at random, on 25 December, and only the four New Year styles on 1 January, by the computer's local date. While the Aloft layout prints its own slips, those wear holiday hats instead. Set `false` to keep the usual styles, without hats, on those days |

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

On Windows, `.\publish.cmd` builds a self-contained copy in `publish\`, which runs without the .NET SDK. The published program does not read user-secrets by default. Its settings live in `appsettings.Production.json` next to the exe.

On first run, if the Client ID or printer name is missing and there is a console to type in, `StreamStub.Worker.exe` asks for them and saves the answers to that file, keeping anything already in it (comments are not kept). When it asks for the Client ID it also offers to change the printer name; press Enter to keep the one shown. `dotnet run` does not ask, so use user-secrets there.

You can also write the file yourself, as `StreamStub.Worker\appsettings.Production.json`, before publishing:

```json
{ "Twitch": { "ClientId": "<your client id>" } }
```

Git ignores that file, but it is copied into `publish\`, replacing the one there, so delete it from `publish\` before giving the copy to someone else. Without a `StreamStub.Worker\appsettings.Production.json`, publishing again keeps the settings file already in `publish\`.

## Where things are stored

- **Client ID:** your user-secrets store, or `appsettings.Production.json` next to the exe for a published copy. It is never written to the repository.
- **Login token:** `%LOCALAPPDATA%\StreamStub\token.json`. It is stored as plain JSON and grants read access to your follow list. Keep it private. Deleting the file makes StreamStub ask you to log in again.
- **Dashboard layout:** `%LOCALAPPDATA%\StreamStub\layout.txt` holds the name of the layout you chose last, for matching slips to it. `aloft-slips.txt` beside it holds `on` or `off` for the Aloft slips switch, once you have used it.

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
| `StreamStub.Worker/Printing` | Slip model and renderer, ESC/POS encoder, file and spooler transports. `Fonts` holds the Aloft slips' lettering |
| `StreamStub.Worker/Web` | `StatusStore`, `LayoutStore` (the chosen layout), the status endpoints and the followed-channels refresher behind the page (served from `wwwroot`; page layouts are in `wwwroot/layouts`) |
| `StreamStub.Worker/Worker.cs` | The polling loop that ties these together |
| `StreamStub.Tests` | xUnit tests |

## Roadmap

- Try the slips on a real receipt printer, then tune the threshold, feed and cut
- Save the tracker's state to disk, so a restart does not forget who was recently live
- Move the poll interval and cooldown into configuration

## Licence

Released under the [MIT licence](LICENSE). The Almendra and Alegreya Sans fonts in `StreamStub.Worker/Printing/Fonts` are under the SIL Open Font License, included beside them.
