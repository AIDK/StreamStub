# Roadmap

StreamStub is a learning project built by pair programming: explain the idea, then write it in small steps (see [CLAUDE.md](CLAUDE.md)). Line numbers below were correct when this list was written (December 2026).

## Done so far

- Slips print on a real receipt printer through `Spooler` mode
- `publish.cmd` builds a self-contained Windows copy
- The README covers the printer defaults and publishing

## Follow-up phase

- [ ] **Save tracker state to disk.** After a restart the first poll is a silent baseline, so streams that went live while the app was down are never announced. See [LiveStateTracker.cs](StreamStub.Worker/Tracking/LiveStateTracker.cs) (lines 14-26).
- [ ] **Recover from a revoked or invalid token.** On a 401, force a token refresh and retry once. See [TwitchApiClient.cs](StreamStub.Worker/TwitchApi/TwitchApiClient.cs) and [TokenProvider.cs](StreamStub.Worker/TwitchAuth/TokenProvider.cs).
- [ ] **Add a 15-second HTTP timeout.** Set `HttpClient.Timeout` on both Twitch clients where they are registered in [Program.cs](StreamStub.Worker/Program.cs).
- [ ] **Cut outage log spam.** A failed poll logs a stack trace every 60 seconds. Log less, and escalate after several failures in a row. See [Worker.cs](StreamStub.Worker/Worker.cs) (line 38).
- [ ] **Make the slip width configurable.** It is fixed at 576 px (80 mm paper), so 58 mm printers don't fit. See `Width` in [SlipRenderer.cs](StreamStub.Worker/Printing/SlipRenderer.cs).
- [ ] **First-run setup prompt (optional).** Ask for the Twitch Client ID and printer name, so friends don't have to edit files. See [Program.cs](StreamStub.Worker/Program.cs).

## Older open items

- [ ] **Poll interval in configuration.** It is fixed at 60 seconds in [Worker.cs](StreamStub.Worker/Worker.cs).
- [ ] **Clearer error for a missing Client ID.** Fail at startup with a message saying how to set it. See [TwitchOptions.cs](StreamStub.Worker/TwitchAuth/TwitchOptions.cs).
- [ ] **JSON-lines file sink.** A `JsonLinesFileSink` that implements `INotificationSink`, as in the original design. See [Notifications](StreamStub.Worker/Notifications).

## Low priority

- [ ] **Lost refresh response.** If the response to a token refresh is lost, the next refresh is rejected and the polling loop blocks while it waits for a device-code login. See [TokenProvider.cs](StreamStub.Worker/TwitchAuth/TokenProvider.cs) (lines 41-52).
