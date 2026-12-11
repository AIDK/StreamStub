using StreamStub.Worker;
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

var host = builder.Build();
host.Run();
