namespace StreamStub.Worker.TwitchAuth;

public sealed class RefreshTokenRejectedException(string message) : Exception(message);
