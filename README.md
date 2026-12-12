# StreamStub

StreamStub watches the Twitch streamers you follow and prints a "stub" when one of them goes live. The plan is a receipt-printer slip with the streamer's logo and a QR code that opens the stream.

**Status:** early. The Twitch side works end to end, and announcements currently go to the console. The receipt printer is not built yet.

## How it works

- A .NET background service polls Twitch every 60 seconds, using the `streams/followed` endpoint, which returns only the followed streamers who are live right now.
- The first poll after startup is a silent baseline, so streams that are already live are not announced.
- A stream is announced when its stream id is new and the streamer has not been seen live in the last 30 minutes. This stops a dropped connection or a restarted stream from producing a second slip.
- A failed poll (network error, timeout, Twitch outage) is logged and skipped. It never changes the tracked state, so an outage cannot cause a flood of repeat announcements.
- Announcements go through an `INotificationSink`. Today the only sink is `ConsoleSink`. A printer will be another sink, and nothing else needs to change.

Authentication uses Twitch's device-code flow with a public client, so there is no client secret. The access token is refreshed automatically, and you only log in again if the refresh token stops working.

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

## Where things are stored

- **Client ID:** your user-secrets store. It is never written to the repository.
- **Login token:** `%LOCALAPPDATA%\StreamStub\token.json`. It is stored as plain JSON and grants read access to your follow list. Keep it private. Deleting the file makes StreamStub ask you to log in again.

## Tests

```powershell
dotnet test
```

The tests cover the live-state logic (baseline, cooldown, outages), the Twitch API client (paging, de-duplication, headers), token handling and the poller's error handling. They use fake HTTP handlers, so no network or Twitch account is needed.

## Project layout

| Folder | Purpose |
| --- | --- |
| `StreamStub.Worker/TwitchAuth` | Device-code login, token refresh and token storage |
| `StreamStub.Worker/TwitchApi` | Typed client and models for the Twitch Helix API |
| `StreamStub.Worker/Tracking` | `LiveStateTracker`, which decides which streams to announce |
| `StreamStub.Worker/Notifications` | `INotificationSink` and `ConsoleSink` |
| `StreamStub.Worker/Worker.cs` | The polling loop that ties these together |
| `StreamStub.Tests` | xUnit tests |

## Roadmap

- Receipt-printer sink (ESC/POS over the network), with the streamer's logo and a QR code linking to the stream
- Save the tracker's state to disk, so a restart does not forget who was recently live
- Recover automatically when Twitch revokes an access token early
- Move the poll interval and cooldown into configuration
- Fail at startup with a clear message when the Client ID is missing

## Licence

Released under the [MIT licence](LICENSE).
