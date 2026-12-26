namespace StreamStub.Worker.Printing;

public static class SlipStyles
{
    public static IReadOnlyList<ISlipStyle> All(TimeZoneInfo? timeZone = null) =>
    [
        new NewspaperStyle(timeZone),
        new TicketStyle(timeZone),
        new ReceiptStyle(timeZone),
        new BoardingPassStyle(timeZone),
        new FortuneStyle(timeZone),
        new RetroTerminalStyle(timeZone),
        new MinimalStyle(timeZone),
        new ArcadeStyle(timeZone),
        new ComicStyle(timeZone),
        new PostcardStyle(timeZone),
    ];

    // The Christmas styles. They are the only styles picked at random on 25 December, but can be pinned by name any day.
    public static IReadOnlyList<ISlipStyle> Seasonal(TimeZoneInfo? timeZone = null) =>
    [
        new ChristmasTreeStyle(timeZone),
        new ChristmasCardStyle(timeZone),
        new ChristmasGiftTagStyle(timeZone),
    ];

    // The New Year styles. They are the only styles picked at random on 1 January, but can be pinned by name any day.
    public static IReadOnlyList<ISlipStyle> NewYear(TimeZoneInfo? timeZone = null) =>
    [
        new NewYearFireworksStyle(timeZone),
        new NewYearToastStyle(timeZone),
        new NewYearCountdownStyle(timeZone),
        new NewYearConfettiStyle(timeZone),
    ];

    // The style with this name (case-insensitive), or every everyday style when the name is empty.
    public static IReadOnlyList<ISlipStyle> Select(string? name, TimeZoneInfo? timeZone = null)
    {
        var all = All(timeZone);
        if (string.IsNullOrWhiteSpace(name))
            return all;

        var named = all.Concat(Seasonal(timeZone)).Concat(NewYear(timeZone)).ToList();
        var match = named.FirstOrDefault(s => s.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is not null
            ? [match]
            : throw new ArgumentException($"Unknown slip style '{name}'. Choose one of: {string.Join(", ", named.Select(s => s.Name))}.");
    }
}
