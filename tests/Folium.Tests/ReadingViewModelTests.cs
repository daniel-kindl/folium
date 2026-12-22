using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class ReadingViewModelTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);
    private static readonly ReadingDate Started = ReadingDate.ForDay(new DateOnly(2026, 12, 2));

    [Fact]
    public void FinishingAsksForTheDateFirst()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());

        reading.RequestStatus(id, ReadingStatus.Finished);

        Assert.NotNull(reading.Date);
        Assert.Equal(DateChoice.Today, reading.Date.Choice);
        Assert.Equal(ReadingStatus.Reading, store.Only.Status);
    }

    [Theory]
    [InlineData(DateChoice.Today, "2026-12-22")]
    [InlineData(DateChoice.Yesterday, "2026-12-21")]
    [InlineData(DateChoice.Day, "2026-12-14")]
    [InlineData(DateChoice.Year, "2026")]
    [InlineData(DateChoice.Unknown, null)]
    public void EachAnswerSavesItsDate(DateChoice choice, string? expected)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.Finished);
        reading.Date!.Day = new DateOnly(2026, 12, 14);
        reading.Date.YearText = "2026";
        reading.Date.Choice = choice;

        reading.ConfirmDate();

        Assert.Null(reading.Date);
        Assert.Equal((ReadingStatus.Finished, expected), (store.Only.Status, store.Only.FinishedOn?.ToString()));
        Assert.Equal(Started, store.Only.StartedOn);
    }

    [Fact]
    public void CancelKeepsTheOldStatus()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.Finished);

        reading.CloseSheet();

        Assert.Null(reading.Date);
        Assert.Equal((ReadingStatus.Reading, 140), (store.Only.Status, store.Only.Progress));
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void YesterdayIsRejectedWhenTheBookStartedToday()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading() with { StartedOn = ReadingDate.ForDay(Today) });
        reading.RequestStatus(id, ReadingStatus.Finished);
        reading.Date!.Choice = DateChoice.Yesterday;

        reading.ConfirmDate();

        Assert.Equal("This is before the day you started.", reading.Date.Error);
        Assert.Equal(ReadingStatus.Reading, store.Only.Status);

        reading.Date.Choice = DateChoice.Today;

        Assert.Equal("", reading.Date.Error);
    }

    [Theory]
    [InlineData("2027", "This date is in the future.")]
    [InlineData("1899", "Enter a year from 1900 to 2026.")]
    [InlineData("", "Enter a year from 1900 to 2026.")]
    [InlineData("last", "Enter a year from 1900 to 2026.")]
    public void AnInvalidYearIsNotSaved(string text, string message)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.Finished);
        reading.Date!.Choice = DateChoice.Year;
        reading.Date.YearText = text;

        reading.ConfirmDate();

        Assert.Equal(message, reading.Date.Error);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void ADayMustBeChosen()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.Finished);
        reading.Date!.Choice = DateChoice.Day;

        reading.ConfirmDate();

        Assert.Equal("Choose a date.", reading.Date.Error);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void MovingToToReadOffersUndoThatRestoresEverything()
    {
        Book before = Reading();
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(before);

        reading.RequestStatus(id, ReadingStatus.ToRead);

        Assert.Equal("Dune is now To read.", reading.UndoMessage);
        Assert.Null(store.Only.Progress);

        reading.Undo();

        Assert.Equal((before.Status, before.Progress, before.StartedOn, before.FinishedOn), (store.Only.Status, store.Only.Progress, store.Only.StartedOn, store.Only.FinishedOn));
        Assert.Equal("", reading.UndoMessage);
    }

    [Fact]
    public void FinishingWithProgressOffersUndo()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.Finished);
        reading.ConfirmDate();

        Assert.True(reading.HasUndo);
        reading.Undo();

        Assert.Equal((ReadingStatus.Reading, 140), (store.Only.Status, store.Only.Progress));
    }

    [Fact]
    public void ReadingAFinishedBookAgainOffersUndoOnlyForARemovedDate()
    {
        Book dated = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished) { FinishedOn = ReadingDate.ForYear(2025) };
        (ReadingViewModel withDate, _, Guid first) = Open(dated);
        (ReadingViewModel withoutDate, _, Guid second) = Open(dated with { FinishedOn = null });

        withDate.RequestStatus(first, ReadingStatus.Reading);
        withoutDate.RequestStatus(second, ReadingStatus.Reading);

        Assert.True(withDate.HasUndo);
        Assert.False(withoutDate.HasUndo);
    }

    [Fact]
    public void AChangeThatRemovesNothingOffersNoUndo()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(new Book(Guid.NewGuid(), "Dune", "Frank Herbert"));

        reading.RequestStatus(id, ReadingStatus.Reading);

        Assert.False(reading.HasUndo);
        Assert.Equal((ReadingStatus.Reading, 0, ReadingDate.ForDay(Today)), (store.Only.Status, store.Only.Progress, store.Only.StartedOn));
    }

    [Fact]
    public void UndoEndsWhenItIsDismissedOrTheLibraryChangesAgain()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.ToRead);

        reading.EndUndo();
        reading.Undo();

        Assert.False(reading.HasUndo);
        Assert.Equal(ReadingStatus.ToRead, store.Only.Status);

        (reading, _, id) = Open(Reading());
        reading.RequestStatus(id, ReadingStatus.ToRead);
        reading.RequestStatus(id, ReadingStatus.Reading);

        Assert.False(reading.HasUndo);
    }

    [Fact]
    public void ThePageSheetSavesAPageInsideTheBook()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());

        reading.OpenPage(id);

        Assert.Equal(("140", "46% of 304 pages"), (reading.Page!.ValueText, reading.Page.Summary));

        reading.Page.ValueText = "157";
        reading.Page.Step(1);

        Assert.Equal(("158", "51% of 304 pages"), (reading.Page.ValueText, reading.Page.Summary));

        reading.SavePage();

        Assert.Null(reading.Page);
        Assert.Equal(158, store.Only.Progress);
    }

    [Theory]
    [InlineData("305")]
    [InlineData("-1")]
    [InlineData("")]
    [InlineData("ten")]
    public void APageOutsideTheBookIsNotSaved(string text)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.OpenPage(id);
        reading.Page!.ValueText = text;

        reading.SavePage();

        Assert.Equal("Enter a page from 0 to 304.", reading.Page.Error);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void TheStepStaysInsideTheBook()
    {
        (ReadingViewModel reading, _, Guid id) = Open(Reading() with { Progress = 304 });
        reading.OpenPage(id);

        reading.Page!.Step(1);
        Assert.Equal("304", reading.Page.ValueText);

        reading.Page.ValueText = "0";
        reading.Page.Step(-1);
        Assert.Equal("0", reading.Page.ValueText);
    }

    [Fact]
    public void ABookWithoutAPageCountUsesAPercentage()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading() with { PageCount = null, Progress = 62 });
        reading.OpenPage(id);

        Assert.True(reading.Page!.IsPercentage);
        reading.Page.ValueText = "101";
        reading.SavePage();
        Assert.Equal("Enter a percentage from 0 to 100.", reading.Page.Error);

        reading.Page.ValueText = "70";
        reading.SavePage();
        Assert.Equal(70, store.Only.Progress);
    }

    [Fact]
    public void TheLastPageOffersFinishAndDoesNotFinishTheBook()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.OpenPage(id);
        Assert.False(reading.Page!.OffersFinish);

        reading.Page.ValueText = "304";

        Assert.True(reading.Page.OffersFinish);
        reading.SavePage();
        Assert.Equal((ReadingStatus.Reading, 304), (store.Only.Status, store.Only.Progress));

        reading.OpenPage(id);
        reading.FinishFromPage();

        Assert.Null(reading.Page);
        Assert.NotNull(reading.Date);
    }

    [Fact]
    public void AFailedSaveKeepsTheSheetAndReportsTheError()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        store.FailWrites = true;
        reading.RequestStatus(id, ReadingStatus.Finished);

        reading.ConfirmDate();

        Assert.NotNull(reading.Date);
        Assert.Equal("Folium could not save this status.", reading.SaveError);
        Assert.False(reading.HasUndo);

        store.FailWrites = false;
        reading.ConfirmDate();

        Assert.Equal("", reading.SaveError);
        Assert.Equal(ReadingStatus.Finished, store.Only.Status);
    }

    [Fact]
    public void EachSavedChangeIsAnnounced()
    {
        (ReadingViewModel reading, _, Guid id) = Open(Reading());
        int changes = 0;
        reading.LibraryChanged += (_, _) => changes++;

        reading.RequestStatus(id, ReadingStatus.ToRead);
        reading.Undo();
        reading.RequestStatus(id, ReadingStatus.Finished);

        Assert.Equal(2, changes);
    }

    [Fact]
    public void AMissingBookChangesNothing()
    {
        (ReadingViewModel reading, MemoryStore store, _) = Open(Reading());

        reading.RequestStatus(Guid.NewGuid(), ReadingStatus.Finished);
        reading.RequestStatus(Guid.NewGuid(), ReadingStatus.ToRead);
        reading.OpenPage(Guid.NewGuid());

        Assert.Null(reading.Date);
        Assert.Null(reading.Page);
        Assert.Equal(0, store.Writes);
    }

    [Theory]
    [InlineData(DateChoice.Yesterday, "2026-12-21")]
    [InlineData(DateChoice.Year, "2026")]
    [InlineData(DateChoice.Unknown, null)]
    public void TheStartDateOfABookBeingReadCanBeChangedAndCleared(DateChoice choice, string? expected)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());

        reading.EditStart(id);

        Assert.Equal(("When did you start?", "Save date"), (reading.Date!.Title, reading.Date.ConfirmLabel));
        Assert.Equal((DateChoice.Day, new DateOnly(2026, 12, 2)), (reading.Date.Choice, reading.Date.Day));

        reading.Date.Choose(choice);
        reading.ConfirmDate();

        Assert.False(reading.HasSheet);
        Assert.Equal(expected, store.Only.StartedOn?.ToString());
        Assert.Equal((ReadingStatus.Reading, 140), (store.Only.Status, store.Only.Progress));
        Assert.False(reading.HasUndo);
    }

    [Fact]
    public void BothDatesOfAFinishedBookCanBeChanged()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Finished("2025", "2026"));

        reading.EditFinish(id);
        Assert.Equal(("When did you finish?", "Save date"), (reading.Date!.Title, reading.Date.ConfirmLabel));
        Assert.Equal((DateChoice.Year, "2026"), (reading.Date.Choice, reading.Date.YearText));
        reading.Date.Choose(DateChoice.Today);
        reading.ConfirmDate();
        reading.EditStart(id);
        Assert.Equal((DateChoice.Year, "2025"), (reading.Date!.Choice, reading.Date.YearText));
        reading.Date.Choose(DateChoice.Unknown);
        reading.ConfirmDate();

        Assert.Equal((null, "2026-12-22"), (store.Only.StartedOn, store.Only.FinishedOn?.ToString()));
        reading.EditStart(id);
        Assert.Equal(DateChoice.Unknown, reading.Date!.Choice);
    }

    [Fact]
    public void AStartAfterTheFinishIsNotSaved()
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Finished("2024", "2025"));
        reading.EditStart(id);
        reading.Date!.YearText = "2026";

        reading.ConfirmDate();

        Assert.Equal("This is after the day you finished.", reading.Date.Error);
        Assert.Equal(0, store.Writes);
    }

    [Fact]
    public void OnlyABookWithTheDateOffersToChangeIt()
    {
        (ReadingViewModel toRead, _, Guid first) = Open(new Book(Guid.NewGuid(), "Dune", "Frank Herbert"));
        (ReadingViewModel reading, _, Guid second) = Open(Reading());

        toRead.EditStart(first);
        toRead.EditFinish(first);
        reading.EditFinish(second);

        Assert.False(toRead.HasSheet);
        Assert.False(reading.HasSheet);
    }

    [Theory]
    [InlineData("280", 280, 140)]
    [InlineData(" 100 ", 100, 100)]
    [InlineData("", null, 46)]
    public void ThePageCountKeepsTheProgressValid(string text, int? pages, int progress)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.OpenLength(id);
        Assert.Equal("304", reading.Length!.ValueText);
        reading.Length.ValueText = text;

        reading.SaveLength();

        Assert.False(reading.HasSheet);
        Assert.Equal((pages, progress), (store.Only.PageCount, store.Only.Progress));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100000")]
    [InlineData("many")]
    public void AnInvalidPageCountIsNotSaved(string text)
    {
        (ReadingViewModel reading, MemoryStore store, Guid id) = Open(Reading());
        reading.OpenLength(id);
        reading.Length!.ValueText = text;

        reading.SaveLength();

        Assert.Equal("Enter a number from 1 to 99999.", reading.Length.Error);
        Assert.Equal(0, store.Writes);
    }

    private static Book Finished(string started, string finished)
    {
        Assert.True(ReadingDate.TryParse(started, out ReadingDate? startedOn));
        Assert.True(ReadingDate.TryParse(finished, out ReadingDate? finishedOn));
        return new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Finished) { StartedOn = startedOn, FinishedOn = finishedOn };
    }

    private static Book Reading()
    {
        return new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 304, Progress = 140, StartedOn = Started };
    }

    private static (ReadingViewModel Reading, MemoryStore Store, Guid Id) Open(Book book)
    {
        MemoryStore store = new(book);
        LocalClock clock = new(new DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero), TimeSpan.Zero);
        return (new ReadingViewModel(new PersonalLibrary(store, clock), clock), store, book.Id);
    }

    private sealed class MemoryStore(Book book) : IBookStore
    {
        private LibrarySnapshot _snapshot = new([book], []);

        public bool FailWrites { get; set; }

        public int Writes { get; private set; }

        public Book Only => _snapshot.Books[0];

        public LibrarySnapshot Read()
        {
            return _snapshot;
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            if (FailWrites)
            {
                throw new LibraryStoreException("The test store refuses writes.");
            }

            Writes++;
            _snapshot = snapshot;
        }
    }
}
