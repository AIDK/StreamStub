using Microsoft.Extensions.Options;
using StreamStub.Worker.TwitchAuth;
using System.Net;
using System.Net.Http.Json;

namespace StreamStub.Worker.TwitchApi;

public sealed class TwitchApiClient(HttpClient client, IAccessTokenProvider tokens, IOptions<TwitchOptions> options)
{
    public async Task<TwitchUser> GetCurrentUserAsync(CancellationToken ct)
    {
        using var res = await SendAsync("users", ct);
        res.EnsureSuccessStatusCode();

        var data = await res.Content.ReadFromJsonAsync<UsersResponse>(ct)
            ?? throw new InvalidOperationException("Twitch returned no user for this token");

        return data.Data.FirstOrDefault()
            ?? throw new InvalidOperationException("Twitch returned no user for this token");
    }

    // Profile details for any number of ids; Twitch takes at most 100 per request. Unknown ids are simply missing.
    public async Task<IReadOnlyList<TwitchUser>> GetUsersAsync(IEnumerable<string> ids, CancellationToken ct)
    {
        var users = new List<TwitchUser>();

        foreach (var batch in ids.Distinct().Chunk(100))
        {
            var url = "users?" + string.Join("&", batch.Select(id => $"id={Uri.EscapeDataString(id)}"));

            using var res = await SendAsync(url, ct);
            res.EnsureSuccessStatusCode();

            var data = await res.Content.ReadFromJsonAsync<UsersResponse>(ct)
                ?? throw new InvalidOperationException("Twitch returned no users result");

            users.AddRange(data.Data);
        }

        return users;
    }

    public async Task<IReadOnlyList<FollowedChannel>> GetFollowedChannelsAsync(string userId, CancellationToken ct)
    {
        var channels = new List<FollowedChannel>();
        string? cursor = null;

        do
        {
            //STEP: build the URL for every loop (first 100)
            var url = $"channels/followed?user_id={Uri.EscapeDataString(userId)}&first=100";

            //STEP: after initial page is returned, request next page (i.e. cursor)
            if (!string.IsNullOrEmpty(cursor))
                url += $"&after={Uri.EscapeDataString(cursor)}";

            using var res = await SendAsync(url, ct);
            res.EnsureSuccessStatusCode();

            var data = await res.Content.ReadFromJsonAsync<FollowedChannelsResponse>(ct)
                ?? throw new InvalidOperationException("Twitch returned no followed channel results for this user");

            // add results
            channels.AddRange(data.Data);

            //NOTE: set cursor to next page
            cursor = data.Pagination?.Cursor;

        } while (!string.IsNullOrEmpty(cursor));

        return channels;
    }

    public async Task<IReadOnlyList<LiveStream>> GetFollowedStreamsAsync(string userId, CancellationToken ct)
    {
        var seen = new HashSet<string>();
        var streams = new List<LiveStream>();
        string? cursor = null;

        do
        {
            var url = $"streams/followed?user_id={Uri.EscapeDataString(userId)}&first=100";
            if (!string.IsNullOrEmpty(cursor))
                url += $"&after={Uri.EscapeDataString(cursor)}";

            using var res = await SendAsync(url, ct);
            res.EnsureSuccessStatusCode();

            var data = await res.Content.ReadFromJsonAsync<StreamsResponse>(ct)
                ?? throw new InvalidOperationException("Twitch returned no streams result");

            foreach (var stream in data.Data)
            {
                if (seen.Add(stream.Id))
                    streams.Add(stream);
            }

            cursor = data.Pagination?.Cursor;

        } while (!string.IsNullOrEmpty(cursor));

        return streams;
    }

    // Null when the channel is not live right now.
    public async Task<LiveStream?> GetStreamByLoginAsync(string login, CancellationToken ct)
    {
        using var res = await SendAsync($"streams?user_login={Uri.EscapeDataString(login)}&first=1", ct);
        res.EnsureSuccessStatusCode();

        var data = await res.Content.ReadFromJsonAsync<StreamsResponse>(ct)
            ?? throw new InvalidOperationException("Twitch returned no streams result");

        return data.Data.FirstOrDefault();
    }

    // A 401 usually means the token was revoked before it expired: refresh it and try once more.
    private async Task<HttpResponseMessage> SendAsync(string url, CancellationToken ct)
    {
        var token = await tokens.GetAccessTokenAsync(ct);
        var response = await SendWithTokenAsync(url, token, ct);

        if (response.StatusCode != HttpStatusCode.Unauthorized)
            return response;

        response.Dispose();
        token = await tokens.RefreshAccessTokenAsync(token, ct);

        return await SendWithTokenAsync(url, token, ct);
    }

    private async Task<HttpResponseMessage> SendWithTokenAsync(string url, string token, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("Client-Id", options.Value.ClientId);

        return await client.SendAsync(request, ct);
    }
}
