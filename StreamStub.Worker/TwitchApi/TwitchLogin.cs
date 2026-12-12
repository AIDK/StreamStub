using System.Text.RegularExpressions;

namespace StreamStub.Worker.TwitchApi;

public static partial class TwitchLogin
{
    // Twitch logins are 1 to 25 letters, digits or underscores.
    [GeneratedRegex("^[A-Za-z0-9_]{1,25}$")]
    private static partial Regex LoginPattern();

    // Accepts a bare login or a twitch.tv link such as https://www.twitch.tv/name, twitch.tv/name or m.twitch.tv/name?sr=a.
    public static bool TryParse(string? input, out string login)
    {
        login = "";
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var text = input.Trim();
        var candidate = text;

        if (text.Contains('/') || text.Contains('.'))
        {
            var withScheme = text.Contains("://") ? text : $"https://{text}";
            if (!Uri.TryCreate(withScheme, UriKind.Absolute, out var uri))
                return false;

            var host = uri.Host.ToLowerInvariant();
            if (host != "twitch.tv" && !host.EndsWith(".twitch.tv"))
                return false;

            candidate = uri.AbsolutePath.Trim('/').Split('/')[0];
        }

        if (!LoginPattern().IsMatch(candidate))
            return false;

        login = candidate.ToLowerInvariant();
        return true;
    }
}
