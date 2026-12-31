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
        new ComicStyle(timeZone),
        new PostcardStyle(timeZone),
        new RetroTvStyle(timeZone),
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

    // The styles that match the Aloft dashboard layout. They replace the others while that layout is chosen;
    // a hat makes the 25 December or 1 January version. Any of them can be pinned by name.
    public static IReadOnlyList<ISlipStyle> Aloft(TimeZoneInfo? timeZone = null, AloftHat hat = AloftHat.None) =>
    [
        new AloftIslandsStyle(timeZone, hat),
        new AloftStorybookStyle(timeZone, hat),
        new AloftChartStyle(timeZone, hat),
        new AloftNightfallStyle(timeZone, hat),
        new AloftWandererStyle(timeZone, hat),
        new AloftBalloonStyle(timeZone, hat),
        new AloftWhaleStyle(timeZone, hat),
        new AloftLighthouseStyle(timeZone, hat),
        new AloftBottleStyle(timeZone, hat),
        new AloftCuckooStyle(timeZone, hat),
        new AloftAnglerStyle(timeZone, hat),
        new AloftShipStyle(timeZone, hat),
        new AloftNoticeStyle(timeZone, hat),
        new AloftExpressStyle(timeZone, hat),
    ];

    // The style with this name (case-insensitive), or every everyday style when the name is empty.
    public static IReadOnlyList<ISlipStyle> Select(string? name, TimeZoneInfo? timeZone = null)
    {
        var all = All(timeZone);
        if (string.IsNullOrWhiteSpace(name))
            return all;

        var named = all.Concat(Seasonal(timeZone)).Concat(NewYear(timeZone))
            .Concat(Enum.GetValues<AloftHat>().SelectMany(hat => Aloft(timeZone, hat))).ToList();
        var match = named.FirstOrDefault(s => s.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is not null
            ? [match]
            : throw new ArgumentException($"Unknown slip style '{name}'. Choose one of: {string.Join(", ", named.Select(s => s.Name))}.");
    }
}
