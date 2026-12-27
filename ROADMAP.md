# Roadmap

StreamStub is a learning project built by pair programming: explain the idea, then write it in small steps (see [CLAUDE.md](CLAUDE.md)). Line numbers below were correct when this list was written (December 2026).

## Done so far

- Slips print on a real receipt printer through `Spooler` mode
- `publish.cmd` builds a self-contained Windows copy
- The README covers the printer defaults and publishing
- A revoked token is refreshed and the request retried once
- Twitch requests time out after 15 seconds
- An outage logs one stack trace, then one line per failed poll (error level from the fifth)
- A missing Client ID is reported once, in the console and on the status page
- A published copy asks for the Client ID and printer name on first run
- A rejected refresh token is an error instead of a device-code login that blocks polling

## Follow-up phase

- [ ] **Save tracker state to disk.** After a restart the first poll is a silent baseline, so streams that went live while the app was down are never announced. See [LiveStateTracker.cs](StreamStub.Worker/Tracking/LiveStateTracker.cs) (lines 14-26).
- [ ] **Make the slip width configurable.** It is fixed at 576 px (80 mm paper), so 58 mm printers don't fit. See `Width` in [SlipRenderer.cs](StreamStub.Worker/Printing/SlipRenderer.cs).

## Older open items

- [ ] **Poll interval in configuration.** It is fixed at 60 seconds in [Worker.cs](StreamStub.Worker/Worker.cs).
- [ ] **JSON-lines file sink.** A `JsonLinesFileSink` that implements `INotificationSink`, as in the original design. See [Notifications](StreamStub.Worker/Notifications).
