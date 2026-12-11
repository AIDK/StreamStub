namespace StreamStub.Worker.TwitchAuth;

public static class TokenDecider
{
    public static TokenAction Decide(StoredToken? token, TimeSpan window, DateTimeOffset now)
    {
        //STEP: no token - login
        if (token is null)
            return TokenAction.Login;

        //STEP: token expires - refresh
        if (token.ExpiresWithin(window, now))
            return TokenAction.Refresh;

        return TokenAction.UseStored;
    }
}
