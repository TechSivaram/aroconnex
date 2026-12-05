
using AroConnex.Adapter.Abstractions;
using Xunit;

namespace AroConnex.Tests;

public sealed class DateSearchRangeParserTests
{
    [Theory]
    [InlineData("2024")]
    [InlineData("2024-02")]
    [InlineData("2024-02-29")]
    [InlineData("2025-02-01T10:15:00Z")]
    [InlineData("2025-02-01T10:15:00+05:30")]
    public void TryParse_AcceptsSupportedDatePrecisions(string input)
    {
        var parsed = DateSearchRangeParser.TryParse(input, out var range);

        Assert.True(parsed);
        Assert.NotNull(range);
        Assert.NotNull(range!.Start);
        Assert.NotNull(range.EndExclusive);
        Assert.True(range.EndExclusive > range.Start);
    }

    [Theory]
    [InlineData("2023-02-29")]
    [InlineData("2024-13-01")]
    [InlineData("2024-02-30")]
    [InlineData("2025-02-01T10:15:00+14:01")]
    [InlineData("not-a-date")]
    [InlineData("")]
    public void TryParse_RejectsInvalidDateValues(string input)
    {
        var parsed = DateSearchRangeParser.TryParse(input, out var range);

        Assert.False(parsed);
        Assert.Null(range);
    }

    [Fact]
    public void TryParse_ConvertsExplicitOffsetToUtc()
    {
        var parsed = DateSearchRangeParser.TryParse(
            "2025-02-01T10:15:00+05:30",
            out var range);

        Assert.True(parsed);
        Assert.NotNull(range);
        Assert.Equal(TimeSpan.Zero, range!.Start!.Value.Offset);
        Assert.Equal(
            new DateTimeOffset(2025, 2, 1, 4, 45, 0, TimeSpan.Zero),
            range.Start.Value);
        Assert.Equal(
            TimeSpan.FromSeconds(1),
            range.EndExclusive!.Value - range.Start.Value);
    }

    [Fact]
    public void TryParse_UsesCalendarMonthBoundaries()
    {
        var parsed = DateSearchRangeParser.TryParse(
            "2024-02",
            out var range);

        Assert.True(parsed);
        Assert.NotNull(range);

        var localStart = new DateTime(
            2024, 2, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var localEnd = new DateTime(
            2024, 3, 1, 0, 0, 0, DateTimeKind.Unspecified);

        var expectedStartUtc = new DateTimeOffset(
            localStart,
            TimeZoneInfo.Local.GetUtcOffset(localStart))
            .ToUniversalTime();

        var expectedEndUtc = new DateTimeOffset(
            localEnd,
            TimeZoneInfo.Local.GetUtcOffset(localEnd))
            .ToUniversalTime();

        Assert.Equal(expectedStartUtc, range!.Start);
        Assert.Equal(expectedEndUtc, range.EndExclusive);
    }
}
