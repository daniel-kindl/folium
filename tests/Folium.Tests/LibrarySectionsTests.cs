using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class LibrarySectionsTests : IDisposable
{
    private static readonly string[] ReadingTitles = ["Ulysses", "Emma", "Solaris"];
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "folium-" + Guid.NewGuid().ToString("N"));

    public LibrarySectionsTests()
    {
        _ = Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void WithoutAReadingBookTheScreenStartsWithTheLibrary()
    {
        LibraryViewModel library = Open(Book("Dune", ReadingStatus.Finished), Book("Kytice", ReadingStatus.ToRead));

        Assert.False(library.Sections.ShowReading);
        Assert.Empty(library.Sections.Reading);
        Assert.Equal(["Dune", "Kytice"], Titles(library.Sections.Others), StringComparer.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void ReadingBooksAreOnTopAndNotRepeated(int count)
    {
        Book[] reading = [.. ReadingTitles.Take(count).Select(title => Book(title, ReadingStatus.Reading))];
        LibraryViewModel library = Open([.. reading, Book("Kytice", ReadingStatus.ToRead), Book("Dune", ReadingStatus.Finished)]);

        Assert.True(library.Sections.ShowReading);
        Assert.Equal(reading.Select(book => book.Title).Order(StringComparer.Ordinal), Titles(library.Sections.Reading), StringComparer.Ordinal);
        Assert.Equal(["Dune", "Kytice"], Titles(library.Sections.Others), StringComparer.Ordinal);
    }

    [Fact]
    public void BothPartsFollowTheSortOrder()
    {
        LibraryViewModel library = Open(
            Book("Emma", ReadingStatus.Reading), Book("Ulysses", ReadingStatus.Reading), Book("Dune", ReadingStatus.Finished), Book("Kytice", ReadingStatus.ToRead));

        library.SortCommand.Execute("title-desc");

        Assert.Equal(["Ulysses", "Emma"], Titles(library.Sections.Reading), StringComparer.Ordinal);
        Assert.Equal(["Kytice", "Dune"], Titles(library.Sections.Others), StringComparer.Ordinal);
    }

    [Fact]
    public void TheBookThatWasStartedLastLeadsAndTheOthersFollowTheSortOrder()
    {
        LibraryViewModel library = Open(
            Book("Dune", ReadingStatus.Reading),
            Book("Emma", ReadingStatus.Reading) with { StartedOn = ReadingDate.ForDay(new DateOnly(2026, 3, 1)) },
            Book("Solaris", ReadingStatus.Reading) with { StartedOn = ReadingDate.ForDay(new DateOnly(2026, 12, 2)) },
            Book("Ulysses", ReadingStatus.Reading) with { StartedOn = ReadingDate.ForYear(2026) });

        Assert.Equal(["Solaris"], Titles(library.Sections.Current), StringComparer.Ordinal);
        Assert.Equal(["Dune", "Emma", "Ulysses"], Titles(library.Sections.AlsoReading), StringComparer.Ordinal);
        Assert.True(library.Sections.ShowAlsoReading);
    }

    [Fact]
    public void WithoutAStartDateTheSortOrderChoosesTheFirstBook()
    {
        LibraryViewModel library = Open(Book("Emma", ReadingStatus.Reading), Book("Ulysses", ReadingStatus.Reading));

        library.SortCommand.Execute("title-desc");

        Assert.Equal(["Ulysses"], Titles(library.Sections.Current), StringComparer.Ordinal);
    }

    [Fact]
    public void AFilterShowsAllMatchesInOneList()
    {
        LibraryViewModel library = Open(Book("Emma", ReadingStatus.Reading), Book("Dune", ReadingStatus.Finished));

        library.FilterCommand.Execute("reading");

        Assert.False(library.Sections.ShowReading);
        Assert.Equal(["Emma"], Titles(library.Sections.Others), StringComparer.Ordinal);

        library.FilterCommand.Execute("all");

        Assert.Equal(["Emma"], Titles(library.Sections.Reading), StringComparer.Ordinal);
    }

    [Fact]
    public void AStatusChangeMovesTheBookAndTellsTheView()
    {
        LibraryViewModel library = Open(Book("Emma", ReadingStatus.ToRead));
        List<string?> raised = [];
        library.PropertyChanged += (_, args) => raised.Add(args.PropertyName);

        library.ChangeStatus(library.Books[0].Id, ReadingStatus.Reading);

        Assert.Equal(["Emma"], Titles(library.Sections.Reading), StringComparer.Ordinal);
        Assert.Contains(nameof(LibraryViewModel.Sections), raised, StringComparer.Ordinal);
    }

    private static Book Book(string title, ReadingStatus status)
    {
        return new(Guid.NewGuid(), title, "Author", status);
    }

    private static IEnumerable<string> Titles(IReadOnlyList<BookRow> rows)
    {
        return rows.Select(row => row.Title);
    }

    private LibraryViewModel Open(params Book[] books)
    {
        FileBookStore store = new(Path.Combine(_directory, "library.json"));
        store.Replace(new(books, []));
        return LibraryViewModel.Open(store);
    }
}
