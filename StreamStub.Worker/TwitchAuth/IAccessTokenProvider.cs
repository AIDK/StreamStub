namespace StreamStub.Worker.TwitchAuth;

public interface IAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken ct);
}
