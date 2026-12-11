# CLAUDE.md

StreamStub prints a slip on a receipt printer whenever a followed Twitch streamer goes live. Standalone .NET 10 Worker Service, separate from CashPos.

## How we work

- This is a learning project and we pair-program. Explain the idea before writing code, then let the developer write the next piece. Claude scaffolds boilerplate and reviews; the developer drives the interesting parts (OAuth, polling loop, tracker logic).
- Small steps, one concept at a time. Wait for the developer before moving on.
- Present a plan before larger changes.
- The developer commits. Never run `git commit` or push.
- Never commit secrets. Twitch client id/secret and tokens live in user-secrets or a gitignored file.
- Printer work is parked until a printer is chosen. Keep everything behind `INotificationSink`.

## Design (see plan)

- Auth: Twitch device-code flow, scope `user:read:follows`, refresh token stored locally.
- Detection: poll Get Streams every ~60s (batches of 100), `LiveStateTracker` diffs snapshots. First run seeds silently, live set persisted, per-channel cooldown.
- Sinks: `ConsoleSink`, `JsonLinesFileSink`; printer later.
- Tracker logic is pure and unit tested; Twitch HTTP sits behind an interface.

## Build

`dotnet build` and `dotnet test` from the repo root.
