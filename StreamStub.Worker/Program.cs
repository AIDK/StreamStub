using StreamStub.Worker;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.Printing;
using StreamStub.Worker.Setup;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;
using StreamStub.Worker.Web;

// A published copy carries its web page next to the exe; under dotnet run the project folder's wwwroot is found as usual.
var publishedWebRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
var published = Directory.Exists(publishedWebRoot);
var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    WebRootPath = published ? publishedWebRoot : null,
    // So a published copy reads the settings next to the exe, wherever it is started from.
    ContentRootPath = published ? AppContext.BaseDirectory : null,
});

// First run: ask for what is missing before anything reads it. Not under dotnet run (Development),
// which does not read the file this writes; user-secrets are the place there.
var settingsFile = Path.Combine(AppContext.BaseDirectory, FirstRunSetup.FileName);
if (!builder.Environment.IsDevelopment() && !Console.IsInputRedirected)
    FirstRunSetup.Run(builder.Configuration, settingsFile, Console.In, Console.Out);

var missingClientId = string.IsNullOrWhiteSpace(builder.Configuration[$"{TwitchOptions.SectionName}:{nameof(TwitchOptions.ClientId)}"])
    ? "Twitch Client ID is missing, so StreamStub cannot check who is live. " + (builder.Environment.IsDevelopment()
        ? "From the StreamStub.Worker folder run: dotnet user-secrets set \"Twitch:ClientId\" \"<your client id>\", then restart."
        : $"Set Twitch:ClientId in {settingsFile}, then restart.")
    : null;

// The page has no login, so it only listens on this computer.
var webPort = builder.Configuration.GetValue("Web:Port", 5080);
builder.WebHost.UseUrls($"http://127.0.0.1:{webPort}");

// Without a Client ID every request would fail, so do not poll at all; the error is reported once below.
if (missingClientId is null)
{
    builder.Services.AddHostedService<Worker>();
    builder.Services.AddHostedService<ChannelsRefresher>();
}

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

builder.Services.AddSingleton(sp => new LayoutStore(
    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StreamStub"),
    sp.GetRequiredService<ILogger<LayoutStore>>()));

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
    // Outside the factory, so an unknown style name stops the program at startup.
    var styles = SlipStyles.Select(style);
    builder.Services.AddSingleton(sp =>
    {
        var layout = sp.GetRequiredService<LayoutStore>();
        return new SlipRenderer(
            styles,
            seasonal: holidays ? SlipStyles.Seasonal() : null,
            newYear: holidays ? SlipStyles.NewYear() : null,
            // Aloft has slips of its own, with holiday hats on those two days, unless they are switched off on the page.
            layoutSlips: string.IsNullOrWhiteSpace(style)
                ? new LayoutSlips(() => layout.PrintsAloftSlips,
                    SlipStyles.Aloft(),
                    holidays ? SlipStyles.Aloft(hat: AloftHat.Santa) : [],
                    holidays ? SlipStyles.Aloft(hat: AloftHat.Party) : [])
                : null);
    });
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
        if (missingClientId is not null)
        {
            Console.Error.WriteLine(missingClientId);
            Environment.ExitCode = 1;
            return;
        }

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

if (missingClientId is not null)
{
    host.Logger.LogError("{Message}", missingClientId);
    host.Services.GetRequiredService<StatusStore>().RecordSetupError(missingClientId);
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
