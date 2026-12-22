using System.Globalization;
using Folium.Books;
using Folium.Storage;

namespace Folium.Tests;

public sealed class YearStatsTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("folium-stats-");

    private string LibraryPath => Path.Combine(_directory.FullName, "library.json");

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    [Fact]
    public void MonthsAndBooksWithOnlyAYearAddUpToTheTotal()
    {
        Book[] books = [Finished("Emma", "2026-01-31"), Finished("Dune", "2026-12-01"), Finished("Circe", "2026-12-31"), Finished("Ulysses", "2026"), Finished("Old", "2025-12-31"), Finished("Lost", finishedOn: null)];

        YearStats stats = YearStats.Create(books, year: 2026);

        Assert.Equal((4, "Ulysses"), (stats.Count, Assert.Single(stats.WithoutMonth).Title));
        Assert.Equal("1,0,0,0,0,0,0,0,0,0,0,2", string.Join(',', stats.Months.Select(month => month.Count)));
        Assert.Equal(["Circe", "Dune"], stats.Months[11].Select(book => book.Title), StringComparer.Ordinal);
    }

    [Fact]
    public void ABookThatIsNotFinishedDoesNotCount()
    {
        Book reading = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { StartedOn = ReadingDate.ForYear(2026), PageCount = 600 };

        YearStats stats = YearStats.Create([reading], year: 2026);

        Assert.Equal((0, 0L, 0, null), (stats.Count, stats.Pages, stats.WithoutPages, stats.Longest));
        Assert.Empty(YearStats.Undated([reading]));
    }

    [Theory]
    [InlineData(100, 300, 300, 700, 0, "Dune")]
    [InlineData(100, 0, 300, 400, 1, "Emma")]
    [InlineData(0, 0, 0, 0, 3, null)]
    public void PagesAddUpAndTheFirstTitleWinsATie(int circe, int dune, int emma, long pages, int without, string? longest)
    {
        Book[] books = [Finished("Emma", "2026", emma), Finished("Dune", "2026", dune), Finished("Circe", "2026", circe), Finished("Old", "2025", 900)];

        YearStats stats = YearStats.Create(books, year: 2026);

        Assert.Equal((pages, without, longest), (stats.Pages, stats.WithoutPages, stats.Longest?.Title));
    }

    [Fact]
    public void TheYearsAreThisYearAndEachYearWithABookOrAGoal()
    {
        Book[] books = [Finished("Emma", "2024-05-01"), Finished("Dune", "2024"), Finished("Lost", finishedOn: null)];
        Dictionary<int, int> goals = new() { [2022] = 5, [2024] = 3 };

        Assert.Equal([2026, 2024, 2022], YearStats.Years(books, goals, thisYear: 2026));
        Assert.Equal("Lost", Assert.Single(YearStats.Undated(books)).Title);
    }

    [Fact]
    public void AGoalBelongsToOneYearAndIsKeptAfterARestart()
    {
        PersonalLibrary library = new(new FileBookStore(LibraryPath));
        library.SetGoal(2025, books: 1);
        library.SetGoal(2026, books: 12);
        library.SetGoal(2026, books: 999);

        PersonalLibrary restarted = new(new FileBookStore(LibraryPath));
        Assert.Equal((2, 1, 999), (restarted.Goals.Count, restarted.Goals[2025], restarted.Goals[2026]));

        restarted.SetGoal(2026, books: null);
        Assert.Equal(2025, Assert.Single(new PersonalLibrary(new FileBookStore(LibraryPath)).Goals).Key);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(1000)]
    public void AGoalOutsideTheRangeChangesNothing(int books)
    {
        PersonalLibrary library = new(new FileBookStore(LibraryPath));
        library.SetGoal(2026, books: 12);

        _ = Assert.Throws<ArgumentOutOfRangeException>(() => library.SetGoal(2026, books));

        Assert.Equal(12, library.Goals[2026]);
    }

    [Fact]
    public void AGoalChangeKeepsTheBooksAndTheShelves()
    {
        PersonalLibrary library = new(new FileBookStore(LibraryPath));
        _ = library.Add("Dune", "Frank Herbert");
        _ = library.CreateShelf("Favourites");

        library.SetGoal(2026, books: 12);

        PersonalLibrary restarted = new(new FileBookStore(LibraryPath));
        Assert.Equal("Dune", Assert.Single(restarted.Books).Title);
        Assert.Equal("Favourites", Assert.Single(restarted.Shelves).Name);
    }

    internal static Book Finished(string title, string? finishedOn, int pages = 0)
    {
        ReadingDate? date = finishedOn switch
        {
            null => null,
            { Length: 4 } => ReadingDate.ForYear(int.Parse(finishedOn, CultureInfo.InvariantCulture)),
            _ => ReadingDate.ForDay(DateOnly.Parse(finishedOn, CultureInfo.InvariantCulture)),
        };
        return new(Guid.NewGuid(), title, "Some Author", ReadingStatus.Finished) { FinishedOn = date, PageCount = pages == 0 ? null : pages };
    }
}
