using Folium.Books;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class SpineTests
{
    private static readonly string[] Colours = ["red", "green", "blue", "plum", "ochre", "rust", "slate"];

    [Fact]
    public void TheColourDependsOnlyOnTheIdentifier()
    {
        Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert");
        Book edited = book with { Title = "Duna", Status = ReadingStatus.Finished, Progress = null, PageCount = 612 };

        Assert.Equal(Row(book).Colour, Row(edited).Colour, StringComparer.Ordinal);
        Assert.Equal(Spine.Colour(book.Id), Row(book).Colour, StringComparer.Ordinal);
    }

    [Fact]
    public void KnownIdentifiersKeepTheirColour()
    {
        Assert.Equal("red", Spine.Colour(Guid.Empty), StringComparer.Ordinal);
        Assert.Equal("green", Spine.Colour(new Guid(0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1)), StringComparer.Ordinal);
    }

    [Fact]
    public void EveryColourIsUsed()
    {
        HashSet<string> used = [with(StringComparer.Ordinal), .. Enumerable.Range(0, 700).Select(_ => Spine.Colour(Guid.NewGuid()))];

        Assert.Equal(Colours.Order(StringComparer.Ordinal), used.Order(StringComparer.Ordinal), StringComparer.Ordinal);
    }

    [Fact]
    public void TheSpokenNameHasTheStatusAndTheProgress()
    {
        Book reading = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 304, Progress = 140 };

        Assert.Equal("Dune, Frank Herbert, Reading, 46%, page 140 of 304", Row(reading).AccessibleName);
        Assert.Equal("Dune, Frank Herbert, Reading, 62%", Row(reading with { PageCount = null, Progress = 62 }).AccessibleName);
        Assert.Equal("Dune, Frank Herbert, To read", Row(new Book(Guid.NewGuid(), "Dune", "Frank Herbert")).AccessibleName);
        Assert.Equal("Dune, Frank Herbert, Finished", Row(new Book(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished)).AccessibleName);
    }

    [Fact]
    public void ALargeSpineShowsThePercentageAndThePage()
    {
        Book reading = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 304, Progress = 140 };

        Assert.Equal((46, "46%", "page 140"), (Row(reading).ProgressPercent, Row(reading).PercentText, Row(reading).PageText));
        Assert.Equal("", Row(reading with { PageCount = null, Progress = 62 }).PageText);
    }

    private static BookRow Row(Book book)
    {
        return BookRow.Create(book, ReadingStatusText.Label(book.Status), shelves: null);
    }
}
