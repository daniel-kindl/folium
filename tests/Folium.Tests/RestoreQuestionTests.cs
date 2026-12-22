using System.Globalization;
using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class RestoreQuestionTests
{
    private static readonly LocalClock Clock = new(new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero), TimeSpan.FromHours(1));

    [Theory]
    [InlineData(0, 0, "No saved book is replaced.")]
    [InlineData(0, 2, "No saved book is replaced. The backup replaces the 2 shelves on this phone.")]
    [InlineData(1, 1, "This replaces the 1 book and 1 shelf on this phone with the backup.")]
    [InlineData(13, 3, "This replaces the 13 books and 3 shelves on this phone with the backup.")]
    public void TheMessageGivesTheCountsOfThePhone(int books, int shelves, string message)
    {
        RestoreQuestion question = new(new(Library(books: 42, shelves: 4), ExportedAt: null), Library(books, shelves), Clock);

        Assert.Equal((message, "42 books", "4 shelves", "and 37 more"), (question.Message, question.CountText, question.DetailText, question.MoreText));
        Assert.Equal(["Book 00", "Book 01", "Book 02", "Book 03", "Book 04"], question.Books.Select(book => book.Title), StringComparer.Ordinal);
    }

    [Fact]
    public void AnUnreadableLibraryHasNoCount()
    {
        LibraryViewModel library = LibraryViewModel.Open(new UnreadableStore(), clock: Clock);

        library.PrepareRestore(LibraryBackup.ExportSnapshot(Library(books: 5, shelves: 0), clock: Clock));

        Assert.Equal(("This replaces the unreadable library on this phone with the backup.", "5 books", ""), (library.Restore!.Message, library.Restore.CountText, library.Restore.MoreText));
    }

    [Theory]
    [InlineData("2026-12-18T22:59:00Z", "0 shelves, exported 18 December 2026")]
    [InlineData("2026-12-18T23:01:00Z", "0 shelves, exported 19 December 2026")]
    [InlineData("0001-01-01T00:00:00Z", "0 shelves, exported 1 January 0001")]
    [InlineData("9999-12-31T23:30:00Z", "0 shelves, exported 31 December 9999")]
    public void TheExportDayIsTheLocalDay(string time, string detail)
    {
        RestoreQuestion question = new(new(Library(books: 0, shelves: 0), DateTimeOffset.Parse(time, CultureInfo.InvariantCulture)), current: null, Clock);

        Assert.Equal(detail, question.DetailText);
    }

    [Fact]
    public void AnExportAtTheStartOfTheCalendarHasADayWestOfGreenwich()
    {
        LocalClock west = new(new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero), TimeSpan.FromHours(-5));

        RestoreQuestion question = new(new(Library(books: 0, shelves: 0), DateTimeOffset.MinValue), current: null, west);

        Assert.Equal("0 shelves, exported 1 January 0001", question.DetailText);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheQuestionFitsAndKeepMineGoesBackToTheSettings(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Settings");
            screen.Library.PrepareRestore(LibraryBackup.ExportSnapshot(Library(books: 8, shelves: 1), clock: Clock));
            screen.Library.SetRestoreFileName(" ");
            screen.Update();
            Assert.Contains("Backup file", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();

            screen.Press("Keep mine");

            Assert.True(screen.Library.ShowSettings);
            Assert.Empty(screen.Library.Books);
        }, scale);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AnUnreadableLibraryIsReplacedFromItsScreen(double scale)
    {
        LibraryViewModel library = LibraryViewModel.Open(new UnreadableStore(), clock: Clock);

        await StackScreen.ShowAsync(screen =>
        {
            screen.AssertFits();
            screen.Press("Choose a backup");
            Assert.Equal("Folium could not open the document picker.", library.SaveError);

            library.PrepareRestore(LibraryBackup.ExportSnapshot(Library(books: 8, shelves: 1), clock: Clock));
            screen.Update();
            screen.AssertFits();
            screen.Press("Keep mine");
            Assert.True(library.ShowLoadError);

            library.PrepareRestore(LibraryBackup.ExportSnapshot(Library(books: 8, shelves: 1), clock: Clock));
            screen.Update();
            screen.Press("Back");
            Assert.True(library.ShowLoadError);

            library.PrepareRestore(LibraryBackup.ExportSnapshot(Library(books: 8, shelves: 1), clock: Clock));
            screen.Update();
            screen.Press("Replace library");
            Assert.Equal((true, 8), (library.ShowLibrary, library.Books.Count));
            screen.Press("Settings");
            screen.Press("Goal, None in 2026");
            screen.Press("One more");
            screen.Press("Save goal");
            Assert.True(library.Stats!.HasGoal);
        }, scale, library);
    }

    private static LibrarySnapshot Library(int books, int shelves)
    {
        return new(
            [.. Enumerable.Range(0, books).Select(index => new Book(Guid.NewGuid(), string.Create(CultureInfo.InvariantCulture, $"Book {index:00}"), "Author"))],
            [.. Enumerable.Range(0, shelves).Select(index => new Shelf(Guid.NewGuid(), string.Create(CultureInfo.InvariantCulture, $"Shelf {index}")))]);
    }

    private sealed class UnreadableStore : IBookStore
    {
        public LibrarySnapshot Read()
        {
            throw new LibraryStoreException();
        }

        public void Replace(LibrarySnapshot snapshot)
        {
        }
    }
}
