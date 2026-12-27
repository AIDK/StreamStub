using StreamStub.Worker;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.Printing;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;
using StreamStub.Worker.Web;

// A published copy carries its web page next to the exe; under dotnet run the project folder's wwwroot is found as usual.
var publishedWebRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = Directory.Exists(publishedWebRoot) ? publishedWebRoot : null,
});

// The page has no login, so it only listens on this computer.
var webPort = builder.Configuration.GetValue("Web:Port", 5080);
builder.WebHost.UseUrls($"http://127.0.0.1:{webPort}");

builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<ChannelsRefresher>();

builder.Services.Configure<TwitchOptions>(
    builder.Configuration.GetSection(TwitchOptions.SectionName));

// Twitch normally answers in well under a second; without this a hung request stalls polling for 100s.
var twitchTimeout = TimeSpan.FromSeconds(15);

builder.Services.AddHttpClient<TwitchAuthClient>(c => c.Timeout = twitchTimeout)
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    });

builder.Services.AddHttpClient<TwitchApiClient>(
    c =>
    {
        c.BaseAddress = new Uri("https://api.twitch.tv/helix/");
        c.Timeout = twitchTimeout;
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    });

builder.Services.AddSingleton<ITokenStore, FileTokenStore>();
builder.Services.AddSingleton<IAccessTokenProvider, TokenProvider>();
builder.Services.AddSingleton(new LiveStateTracker(TimeSpan.FromMinutes(30)));

var printer = builder.Configuration.GetSection(PrinterOptions.SectionName).Get<PrinterOptions>() ?? new PrinterOptions();

builder.Services.AddSingleton(new StatusStore(
    TimeSpan.FromSeconds(60),
    printer.Mode != PrinterMode.None,
    printer.Mode == PrinterMode.Spooler ? printer.PrinterName : null));

builder.Services.AddSingleton<ConsoleSink>();
builder.Services.AddSingleton<WebFeedSink>();
builder.Services.AddSingleton<INotificationSink>(sp =>
{
    var sinks = new List<INotificationSink> { sp.GetRequiredService<ConsoleSink>() };
    if (printer.Mode != PrinterMode.None)
        sinks.Add(sp.GetRequiredService<PrinterSink>());

    // Last, so a printer failure is logged but never keeps the page from showing the go-live.
    sinks.Add(sp.GetRequiredService<WebFeedSink>());

    return new CompositeSink(sinks, sp.GetRequiredService<ILogger<CompositeSink>>());
});

if (printer.Mode != PrinterMode.None)
{
    // dotnet run -- --test-print --style ticket : pin one style for a test. Otherwise Printer:Style, otherwise random.
    var styleArg = Array.IndexOf(args, "--style");
    var style = styleArg >= 0 && styleArg + 1 < args.Length ? args[styleArg + 1] : printer.Style;
    // On 25 December and 1 January only that day's holiday styles are picked. A pinned style always wins.
    var holidays = string.IsNullOrWhiteSpace(style) && printer.Seasonal;
    builder.Services.AddSingleton(new SlipRenderer(
        SlipStyles.Select(style),
        seasonal: holidays ? SlipStyles.Seasonal() : null,
        newYear: holidays ? SlipStyles.NewYear() : null));
    builder.Services.AddSingleton(new EscPosEncoder());

    string? previewDirectory = string.IsNullOrWhiteSpace(printer.PreviewDirectory) ? null : printer.PreviewDirectory;

    if (printer.Mode == PrinterMode.Spooler)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("Printer:Mode Spooler needs Windows.");

        builder.Services.AddSingleton<IPrinterTransport>(new SpoolerTransport(printer.PrinterName));
    }
    else
    {
        var directory = string.IsNullOrWhiteSpace(printer.OutputDirectory)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StreamStub", "slips", $"{DateTime.UtcNow.ToLocalTime():yyyyMMdd}")
            : printer.OutputDirectory;

        previewDirectory ??= directory;
        builder.Services.AddSingleton<IPrinterTransport>(new FileTransport(directory));
    }

    builder.Services.AddSingleton(sp => new PrinterSink(
        sp.GetRequiredService<SlipRenderer>(),
        sp.GetRequiredService<EscPosEncoder>(),
        sp.GetRequiredService<IPrinterTransport>(),
        sp.GetRequiredService<ILogger<PrinterSink>>(),
        previewDirectory));
}

var host = builder.Build();
host.UseDefaultFiles();
host.UseStaticFiles();
host.MapStatusEndpoints();

// dotnet run -- --test-print [twitch link or login] : send one slip through the configured sinks and exit.
// With a channel, a live channel's real details are used, so the QR code can be scanned.
var testPrint = Array.IndexOf(args, "--test-print");
if (testPrint >= 0)
{
    var target = testPrint + 1 < args.Length && !args[testPrint + 1].StartsWith("--") ? args[testPrint + 1] : null;
    var stream = SampleStream("some_streamer", "Some Streamer", "Elden Ring");

    if (target is not null)
    {
        if (!TwitchLogin.TryParse(target, out var login))
        {
            Console.Error.WriteLine($"'{target}' is not a Twitch login or twitch.tv link.");
            Environment.ExitCode = 1;
            return;
        }

        try
        {
            var live = await host.Services.GetRequiredService<TwitchApiClient>().GetStreamByLoginAsync(login, CancellationToken.None);
            if (live is null)
            {
                Console.WriteLine($"{login} is not live right now, so this slip uses sample details. The QR code still points at their channel.");
                stream = SampleStream(login, login, "Just Chatting");
            }
            else
            {
                stream = live;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or RefreshTokenRejectedException or TaskCanceledException)
        {
            Console.Error.WriteLine($"Could not look up {login} on Twitch: {ex.Message}");
            Environment.ExitCode = 1;
            return;
        }
    }

    await host.Services.GetRequiredService<INotificationSink>().NotifyAsync(stream, CancellationToken.None);
    return;
}

Console.WriteLine($"Running... open http://127.0.0.1:{webPort}/ to see the status page.");
host.Run();

static LiveStream SampleStream(string login, string name, string game) => new()
{
    Id = "test",
    UserId = "test",
    UserLogin = login,
    UserName = name,
    GameName = game,
    Title = "Test slip",
    StartedAt = DateTimeOffset.UtcNow
};
