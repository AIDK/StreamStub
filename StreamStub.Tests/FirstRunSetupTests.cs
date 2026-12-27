using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using StreamStub.Worker.Setup;

namespace StreamStub.Tests;

public sealed class FirstRunSetupTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("streamstub-setup").FullName;

    private string FilePath => Path.Combine(_folder, FirstRunSetup.FileName);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static IConfigurationRoot Config(string? clientId, string printerName, string mode = "Spooler") =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Twitch:ClientId"] = clientId,
            ["Printer:Mode"] = mode,
            ["Printer:PrinterName"] = printerName
        }).Build();

    private string Run(IConfiguration config, string typed)
    {
        var output = new StringWriter();
        FirstRunSetup.Run(config, FilePath, new StringReader(typed), output);
        return output.ToString();
    }

    private JsonNode Saved() => JsonNode.Parse(File.ReadAllText(FilePath))!;

    [Fact]
    public void Nothing_is_asked_when_both_settings_are_there()
    {
        var output = Run(Config("id", "P"), "other\n");

        Assert.Empty(output);
        Assert.False(File.Exists(FilePath));
    }

    [Fact]
    public void Answers_are_saved_and_applied()
    {
        var config = Config("", "Default printer");

        Run(config, "  \"abc123\"  \nMy Printer\n");

        Assert.Equal("abc123", config["Twitch:ClientId"]);
        Assert.Equal("My Printer", config["Printer:PrinterName"]);
        Assert.Equal("abc123", (string?)Saved()["Twitch"]!["ClientId"]);
        Assert.Equal("My Printer", (string?)Saved()["Printer"]!["PrinterName"]);
    }

    [Fact]
    public void Enter_keeps_the_default_printer_and_does_not_write_it()
    {
        var config = Config("", "Default printer");

        var output = Run(config, "abc123\n\n");

        Assert.Contains("Default printer", output);
        Assert.Equal("Default printer", config["Printer:PrinterName"]);
        Assert.Null(Saved()["Printer"]);
    }

    [Fact]
    public void An_existing_file_keeps_its_other_keys()
    {
        File.WriteAllText(FilePath, """
            {
              // mine
              "web": { "Port": 6000 },
              "twitch": { "clientid": "" },
              "Twitch:ClientId": "",
            }
            """);

        Run(Config("", "P", mode: "None"), "abc123\n");

        var saved = new ConfigurationBuilder().AddJsonFile(FilePath).Build(); // would throw on a duplicate key
        Assert.Equal("abc123", saved["Twitch:ClientId"]);
        Assert.Equal("6000", saved["Web:Port"]);
    }

    [Fact]
    public void Only_the_printer_name_is_asked_when_only_it_is_missing()
    {
        var output = Run(Config("id", ""), "My Printer\n");

        Assert.DoesNotContain("Client ID:", output);
        Assert.Equal("My Printer", (string?)Saved()["Printer"]!["PrinterName"]);
        Assert.Null(Saved()["Twitch"]);
    }

    [Fact]
    public void Skipping_every_question_writes_nothing()
    {
        Run(Config("", "P"), ""); // end of input

        Assert.False(File.Exists(FilePath));
    }
}
