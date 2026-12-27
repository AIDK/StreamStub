using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StreamStub.Worker.TwitchAuth;

namespace StreamStub.Tests;

public class TokenProviderTests
{
    private const string RefreshJson = """{ "access_token": "new-access", "refresh_token": "new-refresh", "expires_in": 14000, "scope": ["user:read:follows"], "token_type": "bearer" }""";

    private sealed class CountingHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }

    private sealed class FlakyStore(StoredToken? onDisk, int failures) : ITokenStore
    {
        private int _failuresLeft = failures;

        public StoredToken? OnDisk { get; private set; } = onDisk;
        public int SaveCalls { get; private set; }

        public Task<StoredToken?> LoadAsync(CancellationToken ct) => Task.FromResult(OnDisk);

        public Task SaveAsync(StoredToken token, CancellationToken ct)
        {
            SaveCalls++;
            if (_failuresLeft-- > 0)
                throw new IOException("disk full");

            OnDisk = token;
            return Task.CompletedTask;
        }
    }

    private static StoredToken ExpiringSoon() => new()
    {
        AccessToken = "old-access",
        RefreshToken = "old-refresh",
        ExpiresAtUtc = DateTimeOffset.UtcNow.AddMinutes(1),
        Scopes = ["user:read:follows"]
    };

    private static TokenProvider CreateProvider(FlakyStore store, CountingHandler handler) => new(
        NullLogger<TokenProvider>.Instance,
        store,
        new TwitchAuthClient(new HttpClient(handler), Options.Create(new TwitchOptions { ClientId = "client" })));

    [Fact]
    public async Task A_refreshed_token_is_returned_and_saved()
    {
        var store = new FlakyStore(ExpiringSoon(), failures: 0);
        var handler = new CountingHandler(RefreshJson);
        var provider = CreateProvider(store, handler);

        var token = await provider.GetAccessTokenAsync(CancellationToken.None);

        Assert.Equal("new-access", token);
        Assert.Equal("new-access", store.OnDisk!.AccessToken);
    }

    [Fact]
    public async Task A_failed_save_after_refresh_keeps_the_new_token_and_retries_the_save()
    {
        var store = new FlakyStore(ExpiringSoon(), failures: 1);
        var handler = new CountingHandler(RefreshJson);
        var provider = CreateProvider(store, handler);

        var first = await provider.GetAccessTokenAsync(CancellationToken.None);
        Assert.Equal("new-access", first);
        Assert.Equal("old-access", store.OnDisk!.AccessToken); // save failed, disk still has the old token

        var second = await provider.GetAccessTokenAsync(CancellationToken.None);

        Assert.Equal("new-access", second);
        Assert.Equal(1, handler.Calls); // the single-use refresh token was not spent twice
        Assert.Equal("new-access", store.OnDisk.AccessToken); // the save was retried and succeeded
        Assert.Equal(2, store.SaveCalls);

        await provider.GetAccessTokenAsync(CancellationToken.None);
        Assert.Equal(2, store.SaveCalls); // nothing left to save
    }

    private static StoredToken Unexpired() => new()
    {
        AccessToken = "old-access",
        RefreshToken = "old-refresh",
        ExpiresAtUtc = DateTimeOffset.UtcNow.AddHours(2),
        Scopes = ["user:read:follows"]
    };

    [Fact]
    public async Task A_forced_refresh_replaces_a_token_that_has_not_expired_only_once()
    {
        var store = new FlakyStore(Unexpired(), failures: 0);
        var handler = new CountingHandler(RefreshJson);
        var provider = CreateProvider(store, handler);

        var first = await provider.RefreshAccessTokenAsync("old-access", CancellationToken.None);
        var second = await provider.RefreshAccessTokenAsync("old-access", CancellationToken.None); // a second caller, same 401

        Assert.Equal("new-access", first);
        Assert.Equal("new-access", second);
        Assert.Equal("new-access", store.OnDisk!.AccessToken);
        Assert.Equal(1, handler.Calls);
    }

    [Fact]
    public async Task A_rejected_forced_refresh_throws_without_starting_a_login()
    {
        var store = new FlakyStore(Unexpired(), failures: 0);
        var handler = new CountingHandler("""{ "message": "Invalid refresh token" }""", HttpStatusCode.BadRequest);
        var provider = CreateProvider(store, handler);

        await Assert.ThrowsAsync<RefreshTokenRejectedException>(
            () => provider.RefreshAccessTokenAsync("old-access", CancellationToken.None));

        Assert.Equal(1, handler.Calls); // no device-code request followed
    }

    [Fact]
    public async Task A_rejected_refresh_of_an_expiring_token_throws_without_starting_a_login()
    {
        var store = new FlakyStore(ExpiringSoon(), failures: 0);
        var handler = new CountingHandler("""{ "message": "Invalid refresh token" }""", HttpStatusCode.BadRequest);
        var provider = CreateProvider(store, handler);

        var ex = await Assert.ThrowsAsync<RefreshTokenRejectedException>(
            () => provider.GetAccessTokenAsync(CancellationToken.None));

        Assert.Contains("Delete token.json", ex.Message);
        Assert.Equal(1, handler.Calls); // no device-code request followed
    }

    [Fact]
    public async Task With_no_saved_token_a_device_code_login_is_started()
    {
        var store = new FlakyStore(null, failures: 0);
        var handler = new CountingHandler("", HttpStatusCode.ServiceUnavailable);
        var provider = CreateProvider(store, handler);

        await Assert.ThrowsAsync<HttpRequestException>(() => provider.GetAccessTokenAsync(CancellationToken.None));

        Assert.Equal(1, handler.Calls); // the device-code request
    }
}
