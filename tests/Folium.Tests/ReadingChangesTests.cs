using Folium.Books;
using Folium.Storage;

namespace Folium.Tests;

public sealed class ReadingChangesTests
{
    private static readonly ReadingDate Today = ReadingDate.ForDay(new DateOnly(2026, 12, 22));
    private static readonly ReadingDate Earlier = ReadingDate.ForDay(new DateOnly(2026, 12, 2));
    private static readonly ReadingDate LastYear = ReadingDate.ForYear(2025);
    private static readonly Dictionary<int, int> Goals = new() { [2026] = 12 };

    [Fact]
    public void StartingABookSetsTodayAndZeroProgress()
    {
        (PersonalLibrary library, Guid id) = Library(new Book(Guid.NewGuid(), "Dune", "Frank Herbert") { PageCount = 612 });

        Book saved = library.SetStatus(id, ReadingStatus.Reading);

        Assert.Equal((ReadingStatus.Reading, 0, Today, null), (saved.Status, saved.Progress, saved.StartedOn, saved.FinishedOn));
        Assert.Equal(612, saved.PageCount);
    }

    [Fact]
    public void ABookAddedAsReadingStartsTodayInOneSave()
    {
        MemoryStore store = new(new LibrarySnapshot([], []));
        PersonalLibrary library = new(store, Clock());

        Book saved = library.Add(new NewBook("Dune", "Frank Herbert") { Status = ReadingStatus.Reading, PageCount = 612 });

        Assert.Equal((ReadingStatus.Reading, 0, Today, null), (saved.Status, saved.Progress, saved.StartedOn, saved.FinishedOn));
        Assert.Equal(612, saved.PageCount);
        Assert.Equal(1, store.Writes);
        Assert.Equal(saved, Assert.Single(store.Saved.Books));
    }

    [Fact]
    public void ABookAddedAsFinishedHasTheGivenDateAndNoStart()
    {
        (PersonalLibrary library, _) = Library(Reading(140, 304));

        Book saved = library.Add(new NewBook("Dune", "Frank Herbert") { Status = ReadingStatus.Finished, FinishedOn = LastYear });

        Assert.Equal((ReadingStatus.Finished, null, null, LastYear), (saved.Status, saved.Progress, saved.StartedOn, saved.FinishedOn));
    }

    [Fact]
    public void ABookAddedAsToReadHasNoDatesAndNoProgress()
    {
        (PersonalLibrary library, _) = Library(Reading(140, 304));

        Book saved = library.Add(new NewBook("Dune", "Frank Herbert"));

        Assert.Equal((ReadingStatus.ToRead, null, null, null), (saved.Status, saved.Progress, saved.StartedOn, saved.FinishedOn));
    }

    [Fact]
    public void ANewBookWithAnImpossibleValueIsNotSaved()
    {
        (PersonalLibrary library, _) = Library(Reading(140, 304));

        _ = Assert.Throws<ReadingInputException>(() => library.Add(new NewBook("Dune", "Frank Herbert") { PageCount = 100_000 }));
        _ = Assert.Throws<ReadingInputException>(() => library.Add(new NewBook("Dune", "Frank Herbert") { FinishedOn = Today }));
        _ = Assert.Throws<ReadingInputException>(() => library.Add(new NewBook("Dune", "Frank Herbert") { Status = ReadingStatus.Finished, FinishedOn = ReadingDate.ForYear(2027) }));
        _ = Assert.Throws<ArgumentNullException>(() => library.Add(null!));

        _ = Assert.Single(library.Books);
    }

    [Fact]
    public void FinishingFromToReadKeepsAnEmptyStart()
    {
        (PersonalLibrary library, Guid id) = Library(new Book(Guid.NewGuid(), "Dune", "Frank Herbert"));

        Book saved = library.SetStatus(id, ReadingStatus.Finished, LastYear);

        Assert.Equal((null, null, LastYear), (saved.Progress, saved.StartedOn, saved.FinishedOn));
    }

    [Fact]
    public void FinishingFromReadingKeepsTheStartAndRemovesProgress()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        Book saved = library.SetStatus(id, ReadingStatus.Finished, Today);

        Assert.Equal((null, Earlier, Today), (saved.Progress, saved.StartedOn, saved.FinishedOn));
        Assert.Equal(304, saved.PageCount);
    }

    [Fact]
    public void FinishingWithoutADateIsAllowed()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        Assert.Null(library.SetStatus(id, ReadingStatus.Finished).FinishedOn);
    }

    [Fact]
    public void ReadingAFinishedBookKeepsTheStartAndRemovesTheFinish()
    {
        (PersonalLibrary library, Guid id) = Library(Finished());

        Book saved = library.SetStatus(id, ReadingStatus.Reading);

        Assert.Equal((0, Earlier, null), (saved.Progress, saved.StartedOn, saved.FinishedOn));
    }

    [Fact]
    public void ReadingAFinishedBookWithoutAStartLeavesItEmpty()
    {
        (PersonalLibrary library, Guid id) = Library(Finished() with { StartedOn = null });

        Assert.Null(library.SetStatus(id, ReadingStatus.Reading).StartedOn);
    }

    [Fact]
    public void ToReadRemovesDatesAndProgress()
    {
        foreach (Book book in new[] { Reading(140, 304), Finished() })
        {
            (PersonalLibrary library, Guid id) = Library(book);

            Book saved = library.SetStatus(id, ReadingStatus.ToRead);

            Assert.Equal((null, null, null), (saved.Progress, saved.StartedOn, saved.FinishedOn));
        }
    }

    [Fact]
    public void TheSameStatusChangesNothing()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        Book saved = library.SetStatus(id, ReadingStatus.Reading);

        Assert.Equal((140, Earlier), (saved.Progress, saved.StartedOn));
    }

    [Fact]
    public void AFinishDateNeedsTheFinishedStatus()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        AssertProblem(ReadingInputProblem.DateNotAllowed, () => library.SetStatus(id, ReadingStatus.Reading, Today));
    }

    [Fact]
    public void AnImpossibleFinishDateIsNotSaved()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        AssertProblem(ReadingInputProblem.FinishBeforeStart, () => library.SetStatus(id, ReadingStatus.Finished, LastYear));
        AssertProblem(ReadingInputProblem.DateInFuture, () => library.SetStatus(id, ReadingStatus.Finished, ReadingDate.ForYear(2027)));

        Assert.Equal(ReadingStatus.Reading, library.Books[0].Status);
    }

    [Theory]
    [InlineData(304, 0)]
    [InlineData(304, 304)]
    [InlineData(null, 0)]
    [InlineData(null, 100)]
    public void ProgressAcceptsItsBounds(int? pageCount, int progress)
    {
        (PersonalLibrary library, Guid id) = Library(Reading(0, pageCount));

        Book saved = library.SetProgress(id, progress);

        Assert.Equal((progress, ReadingStatus.Reading), (saved.Progress, saved.Status));
    }

    [Theory]
    [InlineData(304, -1)]
    [InlineData(304, 305)]
    [InlineData(null, -1)]
    [InlineData(null, 101)]
    public void ProgressOutsideItsBoundsIsNotSaved(int? pageCount, int progress)
    {
        (PersonalLibrary library, Guid id) = Library(Reading(7, pageCount));

        AssertProblem(ReadingInputProblem.ProgressOutOfRange, () => library.SetProgress(id, progress));

        Assert.Equal(7, library.Books[0].Progress);
    }

    [Fact]
    public void OnlyAReadingBookTakesProgress()
    {
        (PersonalLibrary library, Guid id) = Library(Finished());

        AssertProblem(ReadingInputProblem.ProgressOutOfRange, () => library.SetProgress(id, 1));
    }

    [Theory]
    [InlineData(158, 304, 51)]
    [InlineData(303, 304, 99)]
    [InlineData(304, 304, 100)]
    [InlineData(0, 304, 0)]
    [InlineData(62, null, 62)]
    [InlineData(99999, 99999, 100)]
    public void ThePercentageIsRoundedDown(int progress, int? pageCount, int expected)
    {
        Assert.Equal(expected, Reading(progress, pageCount).ProgressPercent);
    }

    [Fact]
    public void ThePercentageFollowsTheStatus()
    {
        Assert.Equal(0, new Book(Guid.NewGuid(), "Dune", "Frank Herbert").ProgressPercent);
        Assert.Equal(100, Finished().ProgressPercent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100000)]
    public void APageCountOutsideTheRangeIsNotSaved(int pageCount)
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        AssertProblem(ReadingInputProblem.PageCountOutOfRange, () => library.SetPageCount(id, pageCount));

        Assert.Equal(304, library.Books[0].PageCount);
    }

    [Theory]
    [InlineData(null, 46, 304, 140)]
    [InlineData(null, 50, 1, 1)]
    [InlineData(null, 100, 99999, 99999)]
    [InlineData(304, 140, null, 46)]
    [InlineData(304, 140, 100, 100)]
    [InlineData(304, 140, 140, 140)]
    [InlineData(304, 140, 320, 140)]
    [InlineData(null, 46, null, 46)]
    public void APageCountChangeKeepsProgressValid(int? before, int progress, int? after, int expected)
    {
        (PersonalLibrary library, Guid id) = Library(Reading(progress, before));

        Book saved = library.SetPageCount(id, after);

        Assert.Equal((after, expected), (saved.PageCount, saved.Progress));
    }

    [Fact]
    public void APageCountOnABookThatIsNotReadAddsNoProgress()
    {
        (PersonalLibrary library, Guid id) = Library(Finished());

        Assert.Null(library.SetPageCount(id, 612).Progress);
    }

    [Fact]
    public void DatesCanBeEditedAndCleared()
    {
        (PersonalLibrary library, Guid id) = Library(Finished());

        Book edited = library.SetDates(id, LastYear, Earlier);
        Book cleared = library.SetDates(id, startedOn: null, finishedOn: null);

        Assert.Equal((LastYear, Earlier), (edited.StartedOn, edited.FinishedOn));
        Assert.Equal((null, null), (cleared.StartedOn, cleared.FinishedOn));
    }

    [Fact]
    public void AReadingBookTakesOnlyAStartDate()
    {
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304));

        Assert.Equal(LastYear, library.SetDates(id, LastYear, finishedOn: null).StartedOn);
        AssertProblem(ReadingInputProblem.DateNotAllowed, () => library.SetDates(id, LastYear, Today));
    }

    [Fact]
    public void AToReadBookTakesNoDates()
    {
        (PersonalLibrary library, Guid id) = Library(new Book(Guid.NewGuid(), "Dune", "Frank Herbert"));

        AssertProblem(ReadingInputProblem.DateNotAllowed, () => library.SetDates(id, Today, finishedOn: null));
        AssertProblem(ReadingInputProblem.DateNotAllowed, () => library.SetDates(id, startedOn: null, Today));
    }

    [Fact]
    public void ImpossibleDatesAreNotSaved()
    {
        (PersonalLibrary library, Guid id) = Library(Finished());

        AssertProblem(ReadingInputProblem.FinishBeforeStart, () => library.SetDates(id, Today, Earlier));
        AssertProblem(ReadingInputProblem.DateInFuture, () => library.SetDates(id, ReadingDate.ForYear(2027), finishedOn: null));

        Assert.Equal(Earlier, library.Books[0].StartedOn);
    }

    [Fact]
    public void UndoRestoresTheExactReadingValues()
    {
        Book before = Reading(140, 304);
        (PersonalLibrary library, Guid id) = Library(before);
        _ = library.SetStatus(id, ReadingStatus.ToRead);

        Book saved = library.RestoreReading(before);

        Assert.Equal((ReadingStatus.Reading, 140, Earlier, null), (saved.Status, saved.Progress, saved.StartedOn, saved.FinishedOn));
    }

    [Fact]
    public void EveryChangeWritesTheWholeLibrary()
    {
        MemoryStore store = new(new([Reading(140, 304), Finished()], [], Goals));
        PersonalLibrary library = new(store, Clock());
        Guid id = library.Books[0].Id;

        Action[] changes =
        [
            () => library.Add("Solaris", "Stanisław Lem"),
            () => library.Edit(id, "New title", "New author"),
            () => library.SetProgress(id, 150),
            () => library.SetPageCount(id, 310),
            () => library.SetDates(id, LastYear, finishedOn: null),
            () => library.SetStatus(id, ReadingStatus.Finished, Today),
            () => library.RestoreReading(Reading(150, 310) with { Id = id }),
            () => library.CreateShelf("Favourites"),
            () => library.SetShelves(id, [library.Shelves[0].Id]),
            () => library.RenameShelf(library.Shelves[0].Id, "Best"),
            () => library.DeleteShelf(library.Shelves[0].Id),
            () => library.Remove(library.Books[1].Id),
        ];
        foreach (Action change in changes)
        {
            change();

            Assert.Equal(library.Books, store.Saved.Books);
            Assert.Equal(Goals, store.Saved.Goals);
            Assert.Equal(Goals, library.Goals);
        }
    }

    [Fact]
    public void AFailedSaveKeepsTheOldValues()
    {
        MemoryStore store = new(new([Reading(140, 304)], []));
        PersonalLibrary library = new(store, Clock());
        store.Fails = true;

        _ = Assert.Throws<LibraryStoreException>(() => library.SetProgress(library.Books[0].Id, 150));

        Assert.Equal(140, library.Books[0].Progress);
    }

    [Fact]
    public void ReplacingTheLibraryReplacesTheGoals()
    {
        MemoryStore store = new(new([Finished()], [], Goals));
        PersonalLibrary library = new(store, Clock());

        library.ReplaceSnapshot(new([], [], new Dictionary<int, int> { [2025] = 3 }));
        Assert.Equal(new Dictionary<int, int> { [2025] = 3 }, library.Goals);

        library.ReplaceAll([]);
        Assert.Empty(library.Goals);
        Assert.Empty(store.Saved.Goals);
    }

    [Fact]
    public void ANewReadingBookStartsAtZero()
    {
        Assert.Equal(0, new Book(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading).Progress);
        Assert.Null(new Book(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished).Progress);
    }

    [Fact]
    public void AStartDateFromAWrongClockDoesNotBlockAStatusChange()
    {
        ReadingDate wrong = ReadingDate.ForYear(2027);
        (PersonalLibrary library, Guid id) = Library(Reading(140, 304) with { StartedOn = wrong });

        Assert.Equal((ReadingStatus.Finished, wrong), (library.SetStatus(id, ReadingStatus.Finished).Status, library.Books[0].StartedOn));
        Assert.Equal((ReadingStatus.Reading, wrong), (library.SetStatus(id, ReadingStatus.Reading).Status, library.Books[0].StartedOn));
        AssertProblem(ReadingInputProblem.FinishBeforeStart, () => library.SetStatus(id, ReadingStatus.Finished, Today));
    }

    [Fact]
    public void OnlyAChangedDateIsCheckedAgainstToday()
    {
        ReadingDate wrong = ReadingDate.ForYear(2027);
        (PersonalLibrary library, Guid id) = Library(Finished() with { StartedOn = null, FinishedOn = wrong });

        Assert.Equal((Earlier, wrong), (library.SetDates(id, Earlier, wrong).StartedOn, library.Books[0].FinishedOn));
        AssertProblem(ReadingInputProblem.DateInFuture, () => library.SetDates(id, ReadingDate.ForYear(2027), wrong));
    }

    private static void AssertProblem(ReadingInputProblem problem, Action change)
    {
        Assert.Equal(problem, Assert.Throws<ReadingInputException>(change).Problem);
    }

    private static Book Reading(int progress, int? pageCount)
    {
        return new Book(Guid.NewGuid(), "The Left Hand of Darkness", "Ursula K. Le Guin", ReadingStatus.Reading)
        {
            PageCount = pageCount,
            Progress = progress,
            StartedOn = Earlier,
        };
    }

    private static Book Finished()
    {
        return new Book(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished) { StartedOn = Earlier, FinishedOn = Today };
    }

    private static (PersonalLibrary Library, Guid Id) Library(Book book)
    {
        return (new PersonalLibrary(new MemoryStore(new([book], [])), Clock()), book.Id);
    }

    private static LocalClock Clock()
    {
        // The local day is 22 December. The UTC day is still 21 December.
        return new LocalClock(new DateTimeOffset(2026, 12, 21, 23, 30, 0, TimeSpan.Zero), TimeSpan.FromHours(1));
    }

    private sealed class MemoryStore(LibrarySnapshot saved) : IBookStore
    {
        public LibrarySnapshot Saved { get; private set; } = saved;

        public bool Fails { get; set; }

        public int Writes { get; private set; }

        public LibrarySnapshot Read()
        {
            return Saved;
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            if (Fails)
            {
                throw new LibraryStoreException("The store is full.");
            }

            Saved = snapshot;
            Writes++;
        }
    }
}
