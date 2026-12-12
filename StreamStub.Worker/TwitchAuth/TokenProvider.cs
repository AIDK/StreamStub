namespace StreamStub.Worker.TwitchAuth;

public sealed class TokenProvider(ILogger<TokenProvider> logger, ITokenStore store, TwitchAuthClient auth) : IAccessTokenProvider
{
    private static readonly TimeSpan RefreshWindow = TimeSpan.FromMinutes(5);
    private readonly SemaphoreSlim _semaphore = new(1, 1);

    // Refresh tokens are single-use: a token that failed to save must not be lost, or the next load sees a dead one.
    private StoredToken? _unsaved;

    public async Task<string> GetAccessTokenAsync(CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);

        try
        {
            if (_unsaved is not null)
                await PersistAsync(_unsaved, ct);

            var storedToken = _unsaved ?? await store.LoadAsync(ct);
            var action = TokenDecider.Decide(storedToken, RefreshWindow, DateTimeOffset.UtcNow); // Decide guarantees non-null

            switch (action)
            {
                case TokenAction.UseStored:
                    return storedToken!.AccessToken;

                case TokenAction.Refresh:

                    try
                    {
                        //STEP: refresh token
                        var refreshed = await auth.RefreshTokenAsync(storedToken!.RefreshToken, ct);
                        //STEP: convert token for saving
                        var stored = StoredToken.From(refreshed, DateTimeOffset.UtcNow);
                        //STEP: save converted token
                        await PersistAsync(stored, ct);
                        //STEP: return refreshed token
                        return stored.AccessToken;
                    }
                    catch (RefreshTokenRejectedException ex)
                    {
                        //NOTE: the token refresh was rejected so we'll trigger the login process again
                        logger.LogWarning("Exception occurred attempting to refresh the token with message {Message}.", ex.Message);
                    }
                    break;

                case TokenAction.Login:
                    break;
            }

            return await GetLoginToken(ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private async Task<string> GetLoginToken(CancellationToken ct)
    {
        var res = await auth.RequestDeviceCodeAsync(ct);
        logger.LogInformation("Go to {Uri} and enter {Code} before it expires at {Time}", res.VerificationUri, res.UserCode, DateTime.UtcNow.AddSeconds(res.ExpiresIn).ToLocalTime());

        //STEP: poll for auth token
        var token = await auth.PollForTokenAsync(res, ct);
        logger.LogInformation("Token received, scopes {Scopes}, expires in {Seconds}s ({Time})", string.Join(",", token.Scope), token.ExpiresIn, DateTime.UtcNow.AddSeconds(token.ExpiresIn).ToLocalTime());

        //STEP: build token and then save it (locally)
        var storedToken = StoredToken.From(token, DateTimeOffset.UtcNow);
        await PersistAsync(storedToken, ct);

        return storedToken.AccessToken;
    }

    private async Task PersistAsync(StoredToken token, CancellationToken ct)
    {
        _unsaved = token;

        try
        {
            await store.SaveAsync(token, ct);
            _unsaved = null;
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogError(ex, "Could not save the token; keeping it in memory and retrying on the next request");
        }
    }
}
