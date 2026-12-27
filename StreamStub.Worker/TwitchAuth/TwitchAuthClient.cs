using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace StreamStub.Worker.TwitchAuth;

public sealed class TwitchAuthClient(HttpClient client, IOptions<TwitchOptions> options)
{
    private const string BaseUrl = "https://id.twitch.tv/oauth2";
    private const string Scope = "user:read:follows";

    public async Task<DeviceCodeResponse> RequestDeviceCodeAsync(CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = options.Value.ClientId, // client id comes from twitch dev console after registering app (dev.twitch.tv/console)
            ["scopes"] = Scope
        });

        using var res = await client.PostAsync($"{BaseUrl}/device", form, ct);
        res.EnsureSuccessStatusCode();

        var parsedResponse =
            await res.Content.ReadFromJsonAsync<DeviceCodeResponse>(ct)
            ?? throw new InvalidOperationException("response object empty");

        return parsedResponse;
    }

    public async Task<TokenResponse> PollForTokenAsync(DeviceCodeResponse device, CancellationToken ct)
    {
        const string AuthPending = "authorization_pending";

        var deadline = DateTime.UtcNow.AddSeconds(device.ExpiresIn);

        //NOTE: we loop while we wait for twitch authentication
        while (DateTime.UtcNow <= deadline)
        {
            ct.ThrowIfCancellationRequested();

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = options.Value.ClientId,
                ["scopes"] = Scope,
                ["device_code"] = device.DeviceCode,
                ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code"
            });

            await Task.Delay(TimeSpan.FromSeconds(device.Interval), ct);

            //STEP: request token
            HttpResponseMessage response;
            try
            {
                response = await client.PostAsync($"{BaseUrl}/token", form, ct);
            }
            catch (TaskCanceledException) when (!ct.IsCancellationRequested)
            {
                continue; // one slow answer should not throw away the code the user is typing in
            }

            using var res = response;

            // twitch returned a successful response so we read the response to get the Token and Scopes
            if (res.IsSuccessStatusCode)
                return await res.Content.ReadFromJsonAsync<TokenResponse>(ct)
                    ?? throw new InvalidOperationException();

            //NOTE: Twitch returns status 400 (bad request) with message 'authorization_pending'
            // if we're waiting for the request to be authenticated.
            //
            // In the meantime we have to continue waiting (by sending another request to twitch) until
            // they responde with either a 'success' or a complete failure (i.e. status 5xx)
            if (res.StatusCode == System.Net.HttpStatusCode.BadRequest)
            {
                var body = await res.Content.ReadFromJsonAsync<TokenAuthResponse>(ct)
                    ?? throw new InvalidOperationException("response object empty");

                //STEP: continue 'waiting'
                if (body.Message == AuthPending)
                    continue;

                throw new InvalidOperationException($"Token polling failed: {body?.Message}");
            }
            else
            {
                //NOTE: something else went horribly wrong here...
                throw new InvalidOperationException("Something went wrong");
            }
        }

        throw new TimeoutException("Token polling timed out");
    }

    public async Task<TokenResponse> RefreshTokenAsync(string refreshToken, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["client_id"] = options.Value.ClientId,
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken
        });

        using var res = await client.PostAsync($"{BaseUrl}/token", form, ct);

        //STEP: evaluate whether the login is dead
        if (res.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized)
        {
            var message = await res.Content.ReadAsStringAsync(ct);
            throw new RefreshTokenRejectedException($"Twitch rejected the refresh token ({(int)res.StatusCode}): {message}");
        }

        //STEP: allow any other failures to be treated as transient
        res.EnsureSuccessStatusCode();

        //STEP: parse and return the refreshed token
        return await res.Content.ReadFromJsonAsync<TokenResponse>(ct)
            ?? throw new InvalidOperationException("response object empty");
    }

    private class TokenAuthResponse
    {
        [JsonPropertyName("status")]
        public int Status { get; set; }

        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }
}
