using System.Text.Json;
using System.Text.Json.Nodes;
using StreamStub.Worker.Printing;
using StreamStub.Worker.TwitchAuth;

namespace StreamStub.Worker.Setup;

// Asks for the settings a new copy cannot work without, and saves the answers next to the exe.
public static class FirstRunSetup
{
    public const string FileName = "appsettings.Production.json";

    private const string ClientIdKey = $"{TwitchOptions.SectionName}:{nameof(TwitchOptions.ClientId)}";
    private const string PrinterNameKey = $"{PrinterOptions.SectionName}:{nameof(PrinterOptions.PrinterName)}";

    // Answers go into the configuration as well as the file, so this run uses them without a restart.
    public static void Run(IConfiguration configuration, string filePath, TextReader input, TextWriter output)
    {
        var printer = configuration.GetSection(PrinterOptions.SectionName).Get<PrinterOptions>() ?? new PrinterOptions();
        var needsClientId = string.IsNullOrWhiteSpace(configuration[ClientIdKey]);
        var needsPrinterName = printer.Mode == PrinterMode.Spooler && string.IsNullOrWhiteSpace(printer.PrinterName);
        if (!needsClientId && !needsPrinterName)
            return;

        output.WriteLine("StreamStub needs a few settings. Press Enter to skip a question.");
        var answers = new Dictionary<string, string>();

        if (needsClientId)
        {
            output.WriteLine("Register a Public application at https://dev.twitch.tv/console/apps and copy its Client ID.");
            Ask(ClientIdKey, "Twitch Client ID: ");
        }

        // A new copy still has the author's printer as its default, so offer to change it along with the Client ID.
        if (printer.Mode == PrinterMode.Spooler)
        {
            Ask(PrinterNameKey, needsPrinterName
                ? "Printer name, as Windows shows it: "
                : $"Printer name, as Windows shows it [Enter keeps \"{printer.PrinterName}\"]: ");
        }

        if (answers.Count == 0)
            return;

        foreach (var (key, value) in answers)
            configuration[key] = value;

        try
        {
            Save(filePath, answers);
            output.WriteLine($"Saved to {filePath}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            output.WriteLine($"Could not save {filePath}, so these answers are used for this run only: {ex.Message}");
        }

        void Ask(string key, string prompt)
        {
            output.Write(prompt);
            var answer = input.ReadLine()?.Trim().Trim('"').Trim();
            if (!string.IsNullOrEmpty(answer))
                answers[key] = answer;
        }
    }

    // Merges into an existing file: only the answered keys change. Comments in the file are not kept.
    private static void Save(string filePath, IReadOnlyDictionary<string, string> answers)
    {
        // Configuration keys ignore case, so the merge must too or the file would end up with a duplicate key.
        var nodeOptions = new JsonNodeOptions { PropertyNameCaseInsensitive = true };
        var readOptions = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

        var existing = File.Exists(filePath) ? File.ReadAllText(filePath) : "";
        var root = string.IsNullOrWhiteSpace(existing)
            ? new JsonObject(nodeOptions)
            : JsonNode.Parse(existing, nodeOptions, readOptions)!.AsObject();

        foreach (var (key, value) in answers)
        {
            var parts = key.Split(':');
            root.Remove(key); // the flat "Section:Key" spelling would clash with the nested one

            if (root[parts[0]] is not JsonObject section)
                root[parts[0]] = section = new JsonObject(nodeOptions);

            section[parts[1]] = value;
        }

        var temp = filePath + ".tmp";
        File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, filePath, overwrite: true);
    }
}
