namespace StreamStub.Worker.TwitchAuth;

public interface ITokenStore
{
    Task<StoredToken?> LoadAsync(CancellationToken ct);
    Task SaveAsync(StoredToken token, CancellationToken ct);
}
