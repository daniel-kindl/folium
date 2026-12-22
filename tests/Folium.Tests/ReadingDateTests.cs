using Folium.Books;

namespace Folium.Tests;

public sealed class ReadingDateTests
{
    [Theory]
    [InlineData("1900")]
    [InlineData("2026")]
    [InlineData("1900-01-01")]
    [InlineData("2026-02-14")]
    [InlineData("2024-02-29")]
    public void AValidDateKeepsItsText(string text)
    {
        Assert.True(ReadingDate.TryParse(text, out ReadingDate? date));
        Assert.Equal(text, date.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1899")]
    [InlineData("1899-12-31")]
    [InlineData("99999")]
    [InlineData(" 2026")]
    [InlineData("+2026")]
    [InlineData("2026-02")]
    [InlineData("2026-02-30")]
    [InlineData("2026-2-14")]
    [InlineData("14.2.2026")]
    [InlineData("soon")]
    public void AnInvalidDateIsRejected(string? text)
    {
        Assert.False(ReadingDate.TryParse(text, out ReadingDate? date));
        Assert.Null(date);
    }

    [Fact]
    public void YearsOutsideTheRangeCannotBeCreated()
    {
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ReadingDate.ForYear(1899));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ReadingDate.ForYear(10000));
        _ = Assert.Throws<ArgumentOutOfRangeException>(() => ReadingDate.ForDay(new DateOnly(1899, 12, 31)));
        Assert.Equal(9999, ReadingDate.ForYear(9999).Year);
    }

    [Theory]
    [InlineData("2026-12-22", false)]
    [InlineData("2026-12-23", true)]
    [InlineData("2026", false)]
    [InlineData("2027", true)]
    [InlineData("2025-12-31", false)]
    public void ADateAfterTodayIsInTheFuture(string text, bool expected)
    {
        Assert.Equal(expected, Date(text).IsAfter(new DateOnly(2026, 12, 22)));
    }

    [Theory]
    [InlineData("2026-02-14", "2026-02-14", true)]
    [InlineData("2026-02-14", "2026-02-15", true)]
    [InlineData("2026-02-14", "2026-02-13", false)]
    [InlineData("2026-02-14", "2026", true)]
    [InlineData("2026", "2026-01-01", true)]
    [InlineData("2026", "2026", true)]
    [InlineData("2026", "2025", false)]
    [InlineData("2026-02-14", "2025", false)]
    [InlineData("2026", "2025-12-31", false)]
    [InlineData("2025-12-31", "2026-01-01", true)]
    public void AFinishCannotBeBeforeTheStart(string start, string finish, bool expected)
    {
        Assert.Equal(expected, Date(finish).CanFollow(Date(start)));
    }

    private static ReadingDate Date(string text)
    {
        Assert.True(ReadingDate.TryParse(text, out ReadingDate? date));
        return date;
    }
}
