using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class AddBookViewModelTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "folium-add-" + Guid.NewGuid().ToString("N"));

    private string LibraryPath => Path.Combine(_directory, "library.json");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task AResultIsSavedWithTheDetailsOfItsEdition()
    {
        FakeOpenLibrary provider = new();
        LibraryViewModel library = LibraryViewModel.Open(new FileBookStore(LibraryPath), provider);
        library.Covers.Answer(keepCovers: false);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        Assert.Equal(("Dune", "Frank Herbert", "604", ReadingStatus.ToRead), (book.Title, book.Author, book.PagesText, book.Status));
        Assert.Equal(("English, 1990", "Ace", "Add book"), (book.EditionLabel, book.EditionPublisher, library.Heading));
        Assert.Equal((true, false), (book.ShowSummary, book.ShowDetailFields));
        Assert.Empty(library.Books);

        book.EditDetailsCommand.Execute(parameter: null);
        Assert.Equal((false, true), (book.ShowSummary, book.ShowDetailFields));
        book.Title = "My title";
        book.Details!.Publisher = "My publisher";
        book.SelectStatusCommand.Execute(ReadingStatus.Reading);
        book.SaveCommand.Execute(parameter: null);

        Assert.True(library.ShowSnackbar);
        Book saved = Assert.Single(LibraryViewModel.Open(new FileBookStore(LibraryPath)).Books);
        Assert.Equal(("My title", "Frank Herbert", 604, ReadingStatus.Reading), (saved.Title, saved.Author, saved.PageCount, saved.Status));
        BookMetadata metadata = Assert.IsType<BookMetadata>(saved.Metadata);
        Assert.Equal(("/works/OL1W", "/books/OL1M", "My publisher", "1990"), (metadata.WorkKey, metadata.EditionKey, metadata.Publisher, metadata.PublicationDate));
        Assert.Equal(("9780441172719", "Paperback", "eng", "A desert planet.", 42), (metadata.Isbn, metadata.Edition, metadata.Language, metadata.Description, metadata.CoverId));
        Assert.True(metadata.Cover.IsEmpty);
    }

    [Fact]
    public void EditingKeepsASavedCoverUntilItIsRemoved()
    {
        BookMetadata metadata = new("/works/OL1W", "/books/OL1M", "Ace", "1990", "", "", "eng", "Description", 42, new byte[] { 1, 2, 3 });
        Book saved = new PersonalLibrary(new FileBookStore(LibraryPath)).Add("Dune", "Frank Herbert", metadata);
        LibraryViewModel library = LibraryViewModel.Open(new FileBookStore(LibraryPath));
        library.OpenCommand.Execute(saved.Id);
        library.EditCommand.Execute(parameter: null);
        library.MetadataEditor!.Description = "Local description";
        library.SaveCommand.Execute(parameter: null);
        BookMetadata edited = Assert.Single(LibraryViewModel.Open(new FileBookStore(LibraryPath)).Books).Metadata!;
        Assert.Equal("Local description", edited.Description);
        Assert.Equal([1, 2, 3], edited.Cover.ToArray());

        library.EditCommand.Execute(parameter: null);
        library.MetadataEditor!.KeepCover = false;
        library.SaveCommand.Execute(parameter: null);

        BookMetadata withoutCover = Assert.Single(LibraryViewModel.Open(new FileBookStore(LibraryPath)).Books).Metadata!;
        Assert.True(withoutCover.Cover.IsEmpty);
        Assert.Equal(42, withoutCover.CoverId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100000")]
    [InlineData("many")]
    public void AWrongPageCountIsNotSaved(string pages)
    {
        LibraryViewModel library = StackScreen.Open();
        AddBookViewModel book = library.StartByHand("Dune", "Frank Herbert");
        book.SelectStatusCommand.Execute(ReadingStatus.Finished);
        book.PagesText = pages;

        book.SaveCommand.Execute(parameter: null);

        Assert.NotEmpty(book.PagesError);
        Assert.False(library.Reading!.HasSheet);
        Assert.Empty(library.Books);
        book.PagesText = "604";
        Assert.Empty(book.PagesError);
    }

    /// <summary>The five answers to the finish question, with the saved date.</summary>
    public static TheoryData<DateChoice, string?> FinishAnswers => new()
    {
        { DateChoice.Today, "2026-12-22" },
        { DateChoice.Yesterday, "2026-12-21" },
        { DateChoice.Day, "2026-12-20" },
        { DateChoice.Year, "2026" },
        { DateChoice.Unknown, null },
    };

    [Theory]
    [MemberData(nameof(FinishAnswers))]
    public void AFinishedBookIsSavedWithTheAnswer(DateChoice answer, string? expected)
    {
        LibraryViewModel library = StackScreen.Open();
        AddBookViewModel book = library.StartByHand("Dune", "Frank Herbert");
        book.SelectStatusCommand.Execute(ReadingStatus.Finished);
        book.SaveCommand.Execute(parameter: null);
        Assert.True(library.Reading!.HasSheet);
        Assert.Empty(library.Books);

        DateSheet question = library.Reading.Date!;
        question.Choose(answer);
        question.Day ??= new DateOnly(2026, 12, 20);
        library.Reading.ConfirmDate();

        Book saved = Assert.Single(library.Books);
        Assert.Equal((ReadingStatus.Finished, expected), (saved.Status, saved.FinishedOn?.ToString()));
        Assert.Equal((false, true, false), (library.Reading.HasSheet, library.ShowLibrary, library.Reading.HasUndo));
        library.ShowStatsCommand.Execute(parameter: null);
        Assert.Equal(expected is null ? "0" : "1", library.Stats!.CountText);
    }

    [Fact]
    public void CancelOfTheFinishQuestionReturnsToTheBookAndSavesNothing()
    {
        LibraryViewModel library = StackScreen.Open();
        AddBookViewModel book = library.StartByHand("Dune", "Frank Herbert");
        book.SelectStatusCommand.Execute(ReadingStatus.Finished);
        book.SaveCommand.Execute(parameter: null);

        Assert.True(library.GoBack());

        Assert.Equal((false, true, "Dune"), (library.Reading!.HasSheet, library.ShowAddBook, book.Title));
        Assert.Empty(library.Books);
        library.Reading.ConfirmDate();
        Assert.Empty(library.Books);
    }

    [Fact]
    public async Task BackClosesOneLayerAtATimeAndWritesNothing()
    {
        LibraryViewModel library = LibraryViewModel.Open(new FileBookStore(LibraryPath), new FakeOpenLibrary());
        library.Covers.Answer(keepCovers: false);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.ChooseEditionCommand.Execute(parameter: null);
        Assert.True(library.GoBack());
        Assert.Equal((true, "Add book"), (book.ShowForm, library.Heading));
        book.SelectStatusCommand.Execute(ReadingStatus.Finished);
        book.SaveCommand.Execute(parameter: null);
        Assert.True(library.GoBack());
        Assert.True(library.ShowAddBook);

        Assert.True(library.GoBack());

        Assert.True(library.ShowFind);
        _ = Assert.Single(library.Add.Find.Results);
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
        Assert.False(library.GoBack());
        Assert.False(File.Exists(LibraryPath));
    }

    [Fact]
    public void ANewBookHasNoShelfTextFromBefore()
    {
        LibraryViewModel library = StackScreen.Open();
        ShelvesViewModel shelves = library.ShelfState!;
        shelves.SelectManagedShelfCommand.Execute(StackScreen.ShelfId);
        Assert.Equal("Favourites", shelves.ShelfNameInput);
        _ = library.StartByHand("Dune", "Frank Herbert");
        Assert.Equal(("", null), (shelves.ShelfNameInput, shelves.ManagedShelfId));
        shelves.ShelfNameInput = "Favourites";
        shelves.CreateShelfCommand.Execute(parameter: null);
        Assert.NotNull(shelves.ShelfNameError);
        Assert.True(library.GoBack());

        _ = library.StartByHand("Emma", "Jane Austen");

        Assert.Equal(("", null), (shelves.ShelfNameInput, shelves.ShelfNameError));
    }

    [Fact]
    public async Task ASecondTapOnAResultKeepsTheWayBack()
    {
        LibraryViewModel library = StackScreen.Open(new FakeOpenLibrary());
        SearchResult result = await library.FindResultAsync().ConfigureAwait(true);
        library.Add.AddResultCommand.Execute(result);
        AddBookViewModel book = library.Add.Book!;

        library.Add.AddResultCommand.Execute(result);
        library.Add.AddByHandCommand.Execute(parameter: null);

        Assert.Same(book, library.Add.Book);
        Assert.True(library.GoBack());
        Assert.True(library.ShowFind);
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
    }

    [Fact]
    public async Task ASecondTapOnAddDoesNotAddASecondBook()
    {
        LibraryViewModel library = StackScreen.Open(new FakeOpenLibrary());
        library.Covers.Answer(keepCovers: false);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);

        book.SaveCommand.Execute(parameter: null);
        book.SaveCommand.Execute(parameter: null);

        _ = Assert.Single(library.Books);
    }

    [Fact]
    public async Task TheSameEditionCanBeAddedAgain()
    {
        LibraryViewModel library = StackScreen.Open(new FakeOpenLibrary());
        library.Covers.Answer(keepCovers: false);
        (await library.ChooseResultAsync().ConfigureAwait(true)).SaveCommand.Execute(parameter: null);
        (await library.ChooseResultAsync().ConfigureAwait(true)).SaveCommand.Execute(parameter: null);

        Assert.Equal(["/books/OL1M", "/books/OL1M"], library.Books.Select(book => book.Metadata!.EditionKey), StringComparer.Ordinal);
        Assert.Equal(2, library.Books.Select(book => book.Id).Distinct().Count());
    }

    [Fact]
    public async Task ABookByHandHasNothingFromAnEarlierResult()
    {
        LibraryViewModel library = StackScreen.Open(new FakeOpenLibrary());
        AddBookViewModel result = await library.ChooseResultAsync().ConfigureAwait(true);
        library.ShelfState!.ToggleMembershipCommand.Execute(StackScreen.ShelfId);
        Assert.NotNull(result.Details);
        _ = library.GoBack();

        library.Add.AddByHandCommand.Execute(parameter: null);
        AddBookViewModel book = library.Add.Book!;
        Assert.Equal(("", "", ""), (book.Title, book.Author, book.PagesText));
        (book.Title, book.Author) = ("Manual", "Author");
        book.SaveCommand.Execute(parameter: null);
        Book saved = Assert.Single(library.Books);
        Assert.Null(saved.Metadata);
        Assert.Empty(saved.ShelfIds);
    }
}
