namespace StreamStub.Worker.TwitchAuth;

public interface IAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken ct);

    // For a token Twitch answered with 401: refreshes it even though it has not expired.
    // Never starts a device-code login, so it cannot leave a poll waiting for the user.
    Task<string> RefreshAccessTokenAsync(string rejectedToken, CancellationToken ct);
}
