namespace StreamStub.Worker.TwitchAuth;

public sealed class StoredToken
{
    public required string AccessToken { get; set; }
    public required string RefreshToken { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public required string[] Scopes { get; set; }

    public bool ExpiresWithin(TimeSpan window, DateTimeOffset now) => (ExpiresAtUtc - now) <= window;

    public static StoredToken From(TokenResponse response, DateTimeOffset now)
    {
        return new StoredToken
        {
            Scopes = response.Scope,
            AccessToken = response.AccessToken,
            ExpiresAtUtc = now.AddSeconds(response.ExpiresIn),
            RefreshToken = response.RefreshToken
        };
    }
}
