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
    ];

    // The style with this name (case-insensitive), or every style when the name is empty.
    public static IReadOnlyList<ISlipStyle> Select(string? name, TimeZoneInfo? timeZone = null)
    {
        var all = All(timeZone);
        if (string.IsNullOrWhiteSpace(name))
            return all;

        var match = all.FirstOrDefault(s => s.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));
        return match is not null
            ? [match]
            : throw new ArgumentException($"Unknown slip style '{name}'. Choose one of: {string.Join(", ", all.Select(s => s.Name))}.");
    }
}
