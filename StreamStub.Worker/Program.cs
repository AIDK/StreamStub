using StreamStub.Worker;
using StreamStub.Worker.Notifications;
using StreamStub.Worker.Printing;
using StreamStub.Worker.Tracking;
using StreamStub.Worker.TwitchApi;
using StreamStub.Worker.TwitchAuth;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<Worker>();

builder.Services.Configure<TwitchOptions>(
    builder.Configuration.GetSection(TwitchOptions.SectionName));

builder.Services.AddHttpClient<TwitchAuthClient>()
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    });

builder.Services.AddHttpClient<TwitchApiClient>(
    c => c.BaseAddress = new Uri("https://api.twitch.tv/helix/"))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
    });

builder.Services.AddSingleton<ITokenStore, FileTokenStore>();
builder.Services.AddSingleton<IAccessTokenProvider, TokenProvider>();
builder.Services.AddSingleton(new LiveStateTracker(TimeSpan.FromMinutes(30)));

var printer = builder.Configuration.GetSection(PrinterOptions.SectionName).Get<PrinterOptions>() ?? new PrinterOptions();

builder.Services.AddSingleton<ConsoleSink>();
builder.Services.AddSingleton<INotificationSink>(sp =>
{
    var sinks = new List<INotificationSink> { sp.GetRequiredService<ConsoleSink>() };
    if (printer.Mode != PrinterMode.None)
        sinks.Add(sp.GetRequiredService<PrinterSink>());

    return new CompositeSink(sinks, sp.GetRequiredService<ILogger<CompositeSink>>());
});

if (printer.Mode != PrinterMode.None)
{
    builder.Services.AddSingleton(new SlipRenderer());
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
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StreamStub", "slips")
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

// dotnet run -- --test-print : send one sample slip through the configured sinks and exit.
if (args.Contains("--test-print"))
{
    var sample = new LiveStream
    {
        Id = "test",
        UserId = "test",
        UserLogin = "some_streamer",
        UserName = "Some Streamer",
        GameName = "Elden Ring",
        Title = "Test slip",
        StartedAt = DateTimeOffset.UtcNow
    };

    await host.Services.GetRequiredService<INotificationSink>().NotifyAsync(sample, CancellationToken.None);
    return;
}

host.Run();
