using System.Text.Json;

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
