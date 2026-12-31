using System.Text.Json;
using StreamStub.Worker.Notifications;

namespace StreamStub.Worker.Web;

public static class StatusEndpoints
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan Heartbeat = TimeSpan.FromSeconds(15);

    public static void MapStatusEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/status", (StatusStore store) => store.Snapshot());
        app.MapGet("/api/events", (StatusStore store) => store.Snapshot().Events);
        app.MapGet("/api/stream", StreamAsync);
        // The custom header on the POSTs forces a CORS preflight, so another website cannot make the browser print slips
        // or change these settings for you.
        app.MapPost("/api/print/{userId}", (HttpContext context, string userId, StatusStore store, IServiceProvider services, ILogger<StatusStore> logger, CancellationToken ct) =>
            context.Request.Headers["X-StreamStub"] != "print"
                ? Task.FromResult(Results.Text("Forbidden.", statusCode: StatusCodes.Status403Forbidden))
                : PrintSlipAsync(userId, store, services.GetService<PrinterSink>(), logger, ct));

        // The page says which layout is chosen, because slips can match it.
        app.MapPost("/api/layout/{layout}", (HttpContext context, string layout, LayoutStore store) =>
            context.Request.Headers["X-StreamStub"] != "layout" ? Results.Text("Forbidden.", statusCode: StatusCodes.Status403Forbidden)
            : store.Choose(layout) ? Results.NoContent()
            : Results.Text("Not a layout name.", statusCode: StatusCodes.Status400BadRequest));

        // The switch in the settings panel: whether the Aloft layout prints its own slips.
        app.MapGet("/api/aloft-slips", (LayoutStore store) => new { on = store.AloftSlips });
        app.MapPost("/api/aloft-slips/{on:bool}", (HttpContext context, bool on, LayoutStore store) =>
        {
            if (context.Request.Headers["X-StreamStub"] != "layout")
                return Results.Text("Forbidden.", statusCode: StatusCodes.Status403Forbidden);

            store.SetAloftSlips(on);
            return Results.NoContent();
        });
    }

    // Prints one slip for a channel that is live right now. Goes straight to the printer, not through the other sinks,
    // because a manual print is not a go-live announcement: no console line, no feed event, no announced-slips count.
    public static async Task<IResult> PrintSlipAsync(string userId, StatusStore store, INotificationSink? printer, ILogger logger, CancellationToken ct)
    {
        if (printer is null)
            return Results.Text("No printer configured.", statusCode: StatusCodes.Status409Conflict);

        var stream = store.GetLive(userId);
        if (stream is null)
            return Results.Text("That channel is not live.", statusCode: StatusCodes.Status404NotFound);

        try
        {
            await printer.NotifyAsync(stream, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Manual print for {Streamer} failed", stream.UserName);
            return Results.Text("Printing failed. Check the printer.", statusCode: StatusCodes.Status500InternalServerError);
        }

        store.RecordManualSlip(userId, DateTimeOffset.UtcNow);
        return Results.NoContent();
    }

    // Server-Sent Events: a full snapshot straight away, then again on every change and at least every 15s.
    private static async Task StreamAsync(HttpContext context, StatusStore store)
    {
        context.Response.Headers.ContentType = "text/event-stream";
        context.Response.Headers.CacheControl = "no-cache";

        var ct = context.RequestAborted;

        try
        {
            while (!ct.IsCancellationRequested)
            {
                var seen = store.Version;
                var json = JsonSerializer.Serialize(store.Snapshot(), Json);
                await context.Response.WriteAsync($"event: status\ndata: {json}\n\n", ct);
                await context.Response.Body.FlushAsync(ct);

                try
                {
                    await store.WaitForChangeAsync(seen, ct).WaitAsync(Heartbeat, ct);
                }
                catch (TimeoutException)
                {
                    // Nothing changed; loop round and send the snapshot again so the page's clocks stay honest.
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The browser went away.
        }
    }
}
