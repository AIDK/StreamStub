using System.Text;
using System.Text.Json;

namespace StreamStub.Worker.TwitchAuth;

public sealed class FileTokenStore(ILogger<FileTokenStore> logger) : ITokenStore
{
    private const string TokenTempFile = "token.json.tmp";
    private const string TokenFile = "token.json";
    private const string AppName = "StreamStub";
    private readonly string _appFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), AppName);

    public async Task<StoredToken?> LoadAsync(CancellationToken ct)
    {
        var file = Path.Combine(_appFolder, TokenFile);

        try
        {
            if (!File.Exists(file))
            {
                logger.LogInformation("Unable to locate the token file");
                return null;
            }

            var contents = await File.ReadAllTextAsync(file, ct);
            var storedToken = JsonSerializer.Deserialize<StoredToken>(contents);
            if (storedToken is not null)
                return storedToken;

            logger.LogWarning("Unable to parse the token file");
            return null;
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Error processing file: {Path}", file);
            return null;
        }
    }

    public async Task SaveAsync(StoredToken token, CancellationToken ct)
    {
        Directory.CreateDirectory(_appFolder);

        var tmp = Path.Combine(_appFolder, TokenTempFile);
        var final = Path.Combine(_appFolder, TokenFile);

        await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(token), ct);
        File.Move(tmp, final, overwrite: true);
    }
}
