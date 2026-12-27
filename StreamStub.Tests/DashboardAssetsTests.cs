using System.Text.RegularExpressions;

namespace StreamStub.Tests;

public class DashboardAssetsTests
{
    [Fact]
    public void EveryLocalFileThePageLoadsExistsInWwwroot()
    {
        var wwwroot = Path.Combine(RepoRoot(), "StreamStub.Worker", "wwwroot");
        var page = File.ReadAllText(Path.Combine(wwwroot, "index.html"));

        var paths = Regex.Matches(page, "<(?:script src|link rel=\"(?:stylesheet|icon)\" href)=\"/([^\"]+)\"")
            .Select(m => m.Groups[1].Value)
            .ToList();

        Assert.Contains("layouts/badges.js", paths);
        Assert.All(paths, p => Assert.True(File.Exists(Path.Combine(wwwroot, p)), $"index.html loads /{p}, which is missing"));
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "StreamStub.slnx")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Repository root not found.");
    }
}
