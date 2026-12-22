using System.Globalization;
using System.Text.Json;
using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class ReadingStorageTests : IDisposable
{
    private const string BOOK_ID = "11111111-1111-1111-1111-111111111111";
    private static readonly Guid BookId = new(0x11111111, 0x1111, 0x1111, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11, 0x11);
    private static readonly byte[] CoverBytes = [1, 2, 3];
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "folium-" + Guid.NewGuid().ToString("N"));

    public ReadingStorageTests()
    {
        _ = Directory.CreateDirectory(_directory);
    }

    private string LibraryPath => Path.Combine(_directory, "library.json");

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void TheStoreKeepsEveryReadingValueAndGoal()
    {
        LibrarySnapshot snapshot = Sample();
        FileBookStore store = new(LibraryPath);

        store.Replace(snapshot);

        AssertSame(snapshot, new FileBookStore(LibraryPath).Read());
        Assert.Equal(4, Version(File.ReadAllText(LibraryPath)));
    }

    [Fact]
    public void ABackupKeepsEveryReadingValueAndGoal()
    {
        LibrarySnapshot snapshot = Sample();
        LocalClock clock = new(new DateTimeOffset(2026, 12, 22, 9, 30, 0, TimeSpan.Zero), TimeSpan.Zero);

        string backup = LibraryBackup.ExportSnapshot(snapshot, clock: clock);

        AssertSame(snapshot, LibraryBackup.ReadSnapshot(backup));
        Assert.Equal(3, Version(backup));
        using JsonDocument document = JsonDocument.Parse(backup);
        Assert.Equal(clock.GetUtcNow(), document.RootElement.GetProperty("exportedAt").GetDateTimeOffset());
    }

    [Fact]
    public void ASpineKeepsItsColourAfterARestartAnEditAndARestore()
    {
        Book[] books = [.. Enumerable.Range(1, 20).Select(_ => new Book(Guid.NewGuid(), "Dune", "Frank Herbert"))];
        string[] colours = Colours(books);
        new FileBookStore(LibraryPath).Replace(new(books, []));
        IReadOnlyList<Book> reopened = new FileBookStore(LibraryPath).Read().Books;
        Assert.Equal(colours, Colours(reopened), StringComparer.Ordinal);

        Book[] edited = [.. reopened.Select(book => book with { Title = "Duna", Status = ReadingStatus.Finished, PageCount = 300 })];
        new FileBookStore(LibraryPath).Replace(new(edited, []));
        Assert.Equal(colours, Colours(new FileBookStore(LibraryPath).Read().Books), StringComparer.Ordinal);

        string backup = LibraryBackup.ExportSnapshot(new FileBookStore(LibraryPath).Read());
        new FileBookStore(LibraryPath).Replace(new([], []));
        new FileBookStore(LibraryPath).Replace(LibraryBackup.ReadSnapshot(backup));

        Assert.Equal(colours, Colours(new FileBookStore(LibraryPath).Read().Books), StringComparer.Ordinal);
    }

    private static string[] Colours(IEnumerable<Book> books)
    {
        return [.. books.Select(book => BookRow.Create(book, status: "", shelves: null).Colour)];
    }

    [Fact]
    public void TheExportTimeDoesNotChangeTheBackupSize()
    {
        DateTimeOffset whole = new(2026, 12, 22, 9, 30, 0, TimeSpan.Zero);

        string first = LibraryBackup.ExportSnapshot(new([], []), clock: new LocalClock(whole, TimeSpan.Zero));
        string second = LibraryBackup.ExportSnapshot(new([], []), clock: new LocalClock(whole.AddTicks(1_234_567), TimeSpan.Zero));

        Assert.Equal(first, second);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AnOldLibraryOpensAndKeepsAnExactCopy(int version)
    {
        string shelves = version == 3 ? "\"shelves\":[]," : "";
        string old = $$"""{"version":{{Text(version)}},{{shelves}}"books":[{"id":"{{BOOK_ID}}","title":"Dune","author":"Frank Herbert","readingStatus":"reading"},{"id":"22222222-2222-2222-2222-222222222222","title":"Solaris","author":"Stanisław Lem","readingStatus":"finished"}]}""";
        File.WriteAllText(LibraryPath, old);
        byte[] bytes = File.ReadAllBytes(LibraryPath);
        FileBookStore store = new(LibraryPath);

        LibrarySnapshot opened = store.Read();
        store.Replace(opened);
        LibrarySnapshot migrated = store.Read();

        Assert.Equal(["Dune", "Solaris"], migrated.Books.Select(book => book.Title), StringComparer.Ordinal);
        Assert.Equal((ReadingStatus.Reading, 0, null, null), Values(migrated.Books[0]));
        Assert.Equal((ReadingStatus.Finished, null, null, null), Values(migrated.Books[1]));
        Assert.Empty(migrated.Goals);
        Assert.Equal(4, Version(File.ReadAllText(LibraryPath)));
        Assert.Equal(bytes, File.ReadAllBytes($"{LibraryPath}.v{Text(version)}.bak"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AnOldBackupRestoresWithoutInventedValues(int version)
    {
        string shelves = version == 2 ? "\"shelves\":[]," : "";
        string old = $$"""{"kind":"personal-library-backup","version":{{Text(version)}},{{shelves}}"books":[{"id":"{{BOOK_ID}}","title":"Dune","author":"Frank Herbert","readingStatus":"reading"}]}""";

        LibrarySnapshot restored = LibraryBackup.ReadSnapshot(old);

        Assert.Equal((ReadingStatus.Reading, 0, null, null), Values(Assert.Single(restored.Books)));
        Assert.Empty(restored.Goals);
    }

    [Fact]
    public void TheVersionThreeCopyKeepsItsCovers()
    {
        string cover = WriteVersionThreeWithCover();
        FileBookStore store = new(LibraryPath);
        store.Replace(store.Read());

        store.Replace(new([], []));

        Assert.True(File.Exists(cover));
        File.Copy(LibraryPath + ".v3.bak", LibraryPath, overwrite: true);
        Assert.Equal(CoverBytes, Assert.Single(store.Read().Books).Metadata!.Cover.ToArray());
    }

    [Fact]
    public void AnUnreadableVersionThreeCopyStopsCoverCleanup()
    {
        string cover = WriteVersionThreeWithCover();
        FileBookStore store = new(LibraryPath);
        store.Replace(store.Read());
        File.WriteAllText(LibraryPath + ".v3.bak", "{");

        store.Replace(new([], []));

        Assert.True(File.Exists(cover));
    }

    [Theory]
    [InlineData("reading", "\"progress\":0")]
    [InlineData("reading", "\"progress\":100")]
    [InlineData("reading", "\"pageCount\":1,\"progress\":1")]
    [InlineData("reading", "\"pageCount\":99999,\"progress\":99999,\"startedOn\":\"2999-01-01\"")]
    [InlineData("finished", "\"startedOn\":\"2026-02-14\",\"finishedOn\":\"2026\"")]
    [InlineData("finished", "\"finishedOn\":\"2999\"")]
    [InlineData("to-read", "\"pageCount\":304")]
    public void ValidReadingValuesOpenAndRestore(string status, string fields)
    {
        File.WriteAllText(LibraryPath, Live(status, fields));

        _ = Assert.Single(new FileBookStore(LibraryPath).Read().Books);
        _ = Assert.Single(LibraryBackup.ReadSnapshot(Backup(status, fields)).Books);
    }

    [Theory]
    [InlineData("reading", "\"pageCount\":304")]
    [InlineData("reading", "\"progress\":-1")]
    [InlineData("reading", "\"progress\":101")]
    [InlineData("reading", "\"progress\":\"half\"")]
    [InlineData("reading", "\"pageCount\":304,\"progress\":305")]
    [InlineData("reading", "\"pageCount\":0,\"progress\":0")]
    [InlineData("reading", "\"pageCount\":100000,\"progress\":0")]
    [InlineData("reading", "\"progress\":0,\"finishedOn\":\"2026\"")]
    [InlineData("finished", "\"progress\":100")]
    [InlineData("finished", "\"startedOn\":\"2026\",\"finishedOn\":\"2025\"")]
    [InlineData("finished", "\"finishedOn\":\"1899\"")]
    [InlineData("finished", "\"finishedOn\":\"2026-02-30\"")]
    [InlineData("finished", "\"startedOn\":\"soon\"")]
    [InlineData("to-read", "\"progress\":0")]
    [InlineData("to-read", "\"startedOn\":\"2026\"")]
    [InlineData("to-read", "\"finishedOn\":\"2026\"")]
    public void InvalidReadingValuesRejectTheWholeFile(string status, string fields)
    {
        AssertRejected(Live(status, fields), Backup(status, fields));
    }

    [Theory]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData(/*lang=json,strict*/ "[{\"year\":2026,\"books\":0}]")]
    [InlineData(/*lang=json,strict*/ "[{\"year\":2026,\"books\":1000}]")]
    [InlineData(/*lang=json,strict*/ "[{\"year\":1899,\"books\":1}]")]
    [InlineData(/*lang=json,strict*/ "[{\"year\":10000,\"books\":1}]")]
    [InlineData(/*lang=json,strict*/ "[{\"year\":2026,\"books\":1},{\"year\":2026,\"books\":2}]")]
    public void InvalidGoalsRejectTheWholeFile(string goals)
    {
        AssertRejected(
            $$"""{"version":4,"shelves":[],"books":[],"goals":{{goals}}}""",
            $$"""{"kind":"personal-library-backup","version":3,"shelves":[],"books":[],"goals":{{goals}}}""");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(999)]
    public void AGoalAcceptsItsBounds(int books)
    {
        File.WriteAllText(LibraryPath, $$"""{"version":4,"shelves":[],"books":[],"goals":[{"year":1900,"books":{{Text(books)}}}]}""");

        Assert.Equal(books, new FileBookStore(LibraryPath).Read().Goals[1900]);
    }

    [Fact]
    public void InvalidValuesAreNeverWritten()
    {
        Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert") { Progress = 4 };
        FileBookStore store = new(LibraryPath);

        _ = Assert.Throws<LibraryStoreException>(() => store.Replace(new([book], [])));
        _ = Assert.Throws<LibraryStoreException>(() => store.Replace(new([], [], new Dictionary<int, int> { [2026] = 0 })));
        _ = Assert.Throws<LibraryBackupException>(() => LibraryBackup.ExportSnapshot(new([book], [])));
        _ = Assert.Throws<LibraryBackupException>(() => LibraryBackup.ExportSnapshot(new([], [], new Dictionary<int, int> { [2026] = 0 })));

        Assert.False(File.Exists(LibraryPath));
    }

    [Fact]
    public void ALaterVersionIsRejected()
    {
        AssertRejected(
            /*lang=json,strict*/ """{"version":5,"shelves":[],"books":[],"goals":[]}""",
            /*lang=json,strict*/ """{"kind":"personal-library-backup","version":4,"shelves":[],"books":[],"goals":[]}""");
    }

    private void AssertRejected(string live, string backup)
    {
        File.WriteAllText(LibraryPath, live);
        byte[] bytes = File.ReadAllBytes(LibraryPath);

        _ = Assert.Throws<LibraryStoreException>(new FileBookStore(LibraryPath).Read);
        _ = Assert.Throws<LibraryBackupException>(() => LibraryBackup.ReadSnapshot(backup));

        Assert.Equal(bytes, File.ReadAllBytes(LibraryPath));
    }

    private static string Live(string status, string fields)
    {
        return $$"""{"version":4,"shelves":[],"goals":[],"books":[{"id":"{{BOOK_ID}}","title":"Dune","author":"Frank Herbert","readingStatus":"{{status}}",{{fields}}}]}""";
    }

    private static string Backup(string status, string fields)
    {
        return $$"""{"kind":"personal-library-backup","version":3,"shelves":[],"goals":[],"books":[{"id":"{{BOOK_ID}}","title":"Dune","author":"Frank Herbert","readingStatus":"{{status}}",{{fields}}}]}""";
    }

    private string WriteVersionThreeWithCover()
    {
        Book book = new(BookId, "Dune", "Frank Herbert", metadata: new("/works/OL1W", "/books/OL1M", "", "", "", "", "", "", CoverId: null, CoverBytes));
        new FileBookStore(LibraryPath).Replace(new([book], []));
        string json = File.ReadAllText(LibraryPath).Replace("\"version\": 4", "\"version\": 3", StringComparison.Ordinal);
        File.WriteAllText(LibraryPath, json);
        return Assert.Single(Directory.GetFiles(LibraryPath + ".covers"));
    }

    private static string Text(int number)
    {
        return number.ToString(CultureInfo.InvariantCulture);
    }

    private static LibrarySnapshot Sample()
    {
        Shelf shelf = new(Guid.NewGuid(), "Favourites");
        return new(
            [
                new Book(Guid.NewGuid(), "Middlemarch", "George Eliot", shelfIds: [shelf.Id]) { PageCount = 880 },
                new Book(Guid.NewGuid(), "The Left Hand of Darkness", "Ursula K. Le Guin", ReadingStatus.Reading)
                {
                    PageCount = 304,
                    Progress = 140,
                    StartedOn = ReadingDate.ForDay(new DateOnly(2026, 12, 2)),
                },
                new Book(Guid.NewGuid(), "Příliš hlučná samota", "Bohumil Hrabal", ReadingStatus.Reading) { Progress = 62 },
                new Book(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished)
                {
                    StartedOn = ReadingDate.ForYear(2025),
                    FinishedOn = ReadingDate.ForDay(new DateOnly(2026, 2, 14)),
                },
            ],
            [shelf],
            new Dictionary<int, int> { [2025] = 10, [2026] = 12 });
    }

    private static void AssertSame(LibrarySnapshot expected, LibrarySnapshot actual)
    {
        Assert.Equal(expected.Books.Select(Everything), actual.Books.Select(Everything));
        Assert.Equal(expected.Shelves, actual.Shelves);
        Assert.Equal(expected.Goals, actual.Goals);
    }

    private static object Everything(Book book)
    {
        return (book.Id, book.Title, book.Author, book.PageCount, Values(book), string.Join(',', book.ShelfIds));
    }

    private static (ReadingStatus Status, int? Progress, ReadingDate? StartedOn, ReadingDate? FinishedOn) Values(Book book)
    {
        return (book.Status, book.Progress, book.StartedOn, book.FinishedOn);
    }

    private static int Version(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json);
        return document.RootElement.GetProperty("version").GetInt32();
    }
}
