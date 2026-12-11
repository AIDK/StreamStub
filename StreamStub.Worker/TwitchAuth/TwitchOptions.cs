namespace StreamStub.Worker.TwitchAuth;

public sealed class TwitchOptions
{
    public const string SectionName = "Twitch";

    public string ClientId { get; set; } = string.Empty;
}
