using Microsoft.Extensions.Logging.Abstractions;
using StreamStub.Worker.Web;

namespace StreamStub.Tests;

public sealed class LayoutStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "streamstub-layout-" + Guid.NewGuid().ToString("N"));

    private LayoutStore NewStore() => new(_folder, NullLogger<LayoutStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void Nothing_is_chosen_at_first()
    {
        Assert.Null(NewStore().Current);
    }

    [Fact]
    public void The_last_choice_is_remembered_after_a_restart()
    {
        var store = NewStore();
        Assert.True(store.Choose("aloft"));
        Assert.True(store.Choose("pop"));
        Assert.True(store.Choose("aloft"));

        Assert.Equal("aloft", store.Current);
        Assert.Equal("aloft", NewStore().Current);
    }

    [Theory]
    [InlineData("")]
    [InlineData("../token")]
    [InlineData("Aloft")]
    [InlineData("a b")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    public void An_id_no_layout_could_have_is_refused(string layout)
    {
        var store = NewStore();
        store.Choose("aloft");

        Assert.False(store.Choose(layout));
        Assert.Equal("aloft", store.Current);
    }

    [Fact]
    public void Aloft_slips_are_printed_by_default_but_only_on_the_aloft_layout()
    {
        var store = NewStore();
        Assert.True(store.AloftSlips);
        Assert.False(store.PrintsAloftSlips);

        store.Choose("aloft");
        Assert.True(store.PrintsAloftSlips);

        store.Choose("pop");
        Assert.False(store.PrintsAloftSlips);
    }

    [Fact]
    public void Aloft_slips_can_be_turned_off_and_on_and_the_switch_survives_a_restart_and_other_layouts()
    {
        var store = NewStore();
        store.Choose("aloft");
        store.SetAloftSlips(false);
        Assert.False(store.PrintsAloftSlips);
        Assert.Equal("aloft", store.Current);

        store.Choose("pop");
        store.Choose("aloft");
        Assert.False(store.PrintsAloftSlips);
        Assert.False(NewStore().PrintsAloftSlips);

        store.SetAloftSlips(true);
        Assert.True(store.PrintsAloftSlips);
        Assert.True(NewStore().PrintsAloftSlips);
    }

    [Fact]
    public void A_damaged_switch_file_counts_as_on()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, LayoutStore.AloftSlipsFileName), "???");

        Assert.True(NewStore().AloftSlips);
    }

    [Fact]
    public void A_damaged_file_counts_as_nothing_chosen()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(Path.Combine(_folder, LayoutStore.FileName), "\0\0{}");

        Assert.Null(NewStore().Current);
    }

    [Fact]
    public void A_choice_that_cannot_be_saved_still_counts_until_the_restart()
    {
        // A file where the folder should be makes every write fail.
        File.WriteAllText(_folder, "");
        try
        {
            var store = NewStore();

            Assert.True(store.Choose("aloft"));
            Assert.Equal("aloft", store.Current);
        }
        finally
        {
            File.Delete(_folder);
        }
    }
}
