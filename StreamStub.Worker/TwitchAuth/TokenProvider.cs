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
                    return await RefreshOrExplainAsync(storedToken!, ct);
            }

            // Only the first run, with no saved token, waits for the user to approve a login.
            return await GetLoginToken(ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task<string> RefreshAccessTokenAsync(string rejectedToken, CancellationToken ct)
    {
        await _semaphore.WaitAsync(ct);

        try
        {
            if (_unsaved is not null)
                await PersistAsync(_unsaved, ct);

            var storedToken = _unsaved ?? await store.LoadAsync(ct)
                ?? throw new RefreshTokenRejectedException("There is no saved Twitch token to refresh.");

            // Another caller already replaced it: the refresh token is single-use, so don't spend another.
            if (storedToken.AccessToken != rejectedToken)
                return storedToken.AccessToken;

            return await RefreshOrExplainAsync(storedToken, ct);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    // A device-code login here would block the poll loop until someone approved it, so a rejected token is an error instead.
    private async Task<string> RefreshOrExplainAsync(StoredToken current, CancellationToken ct)
    {
        try
        {
            return await RefreshAndPersistAsync(current, ct);
        }
        catch (RefreshTokenRejectedException ex)
        {
            // Dead either way; keeping an unsaved copy would hide the user deleting the file.
            _unsaved = null;
            throw new RefreshTokenRejectedException(
                $"Twitch sign-in is no longer valid. Delete token.json (in %LOCALAPPDATA%\\StreamStub) to sign in again. {ex.Message}");
        }
    }

    private async Task<string> RefreshAndPersistAsync(StoredToken current, CancellationToken ct)
    {
        //STEP: refresh token
        var refreshed = await auth.RefreshTokenAsync(current.RefreshToken, ct);
        //STEP: convert token for saving
        var stored = StoredToken.From(refreshed, DateTimeOffset.UtcNow);
        //STEP: save converted token
        await PersistAsync(stored, ct);
        //STEP: return refreshed token
        return stored.AccessToken;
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
