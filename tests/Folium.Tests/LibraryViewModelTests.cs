using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class LibraryViewModelTests : IDisposable
{
    private readonly List<string> _directories = [];

    public void Dispose()
    {
        foreach (string directory in _directories)
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void EmptyLibraryExplainsThatNoBooksAreSaved()
    {
        LibraryViewModel viewModel = Open();

        Assert.Equal("Library", viewModel.Heading);
        Assert.True(viewModel.ShowLibrary);
        Assert.True(viewModel.IsEmpty);
        Assert.False(viewModel.ShowBooks);
        Assert.Equal("Start your stack", viewModel.EmptyMessage);
        Assert.False(viewModel.ShowEditor);
        Assert.False(viewModel.ShowDetails);
        Assert.False(viewModel.ShowConfirm);
        Assert.False(viewModel.ShowLoadError);
    }

    [Fact]
    public void AddRejectsBlankTitleAndKeepsTheEnteredText()
    {
        LibraryViewModel viewModel = Open();
        AddBookViewModel book = viewModel.StartByHand("   ", "Frank Herbert");

        book.SaveCommand.Execute(parameter: null);

        Assert.Equal("Add by hand", viewModel.Heading);
        Assert.True(viewModel.ShowAddBook);
        Assert.Equal("Enter a title.", book.InputError);
        Assert.Equal("   ", book.Title);
        Assert.Equal("Frank Herbert", book.Author);
        Assert.Empty(viewModel.Books);
    }

    [Fact]
    public void AddRejectsBlankAuthorAndKeepsTheEnteredText()
    {
        LibraryViewModel viewModel = Open();
        AddBookViewModel book = viewModel.StartByHand("Dune", " ");

        book.SaveCommand.Execute(parameter: null);

        Assert.Equal("Enter an author.", book.InputError);
        Assert.Equal("Dune", book.Title);
        Assert.Empty(viewModel.Books);
    }

    [Fact]
    public void AddRejectsBlankTitleAndAuthor()
    {
        LibraryViewModel viewModel = Open();
        AddBookViewModel book = viewModel.StartByHand("", "");

        book.SaveCommand.Execute(parameter: null);

        Assert.Equal("Enter a title and an author.", book.InputError);
        Assert.Empty(viewModel.Books);
    }

    [Fact]
    public void AddShowsTheSavedBookAfterRestart()
    {
        (LibraryViewModel viewModel, string path) = OpenAtPath();
        viewModel.AddByHand("  Dune  ", "  Frank Herbert  ");

        Assert.True(viewModel.ShowLibrary);
        Assert.False(viewModel.IsEmpty);
        Assert.True(viewModel.ShowBooks);
        Book saved = Assert.Single(viewModel.Books);
        Assert.Equal("Dune", saved.Title);
        Assert.Equal("Frank Herbert", saved.Author);

        Book reopened = Assert.Single(LibraryViewModel.Open(new FileBookStore(path)).Books);
        Assert.Equal(saved, reopened);
    }

    [Fact]
    public void AddAllowsTwoBooksWithTheSameTitleAndAuthor()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Dune", "Frank Herbert");

        Assert.Equal(2, viewModel.Books.Count);
        Assert.NotEqual(viewModel.Books[0].Id, viewModel.Books[1].Id);
    }

    [Fact]
    public void OpenShowsTheSelectedBook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Book", viewModel.Heading);
        Assert.Equal("Dune", viewModel.SelectedTitle);
        Assert.Equal("Frank Herbert", viewModel.SelectedAuthor);
    }

    [Fact]
    public void OpenUnknownBookStaysOnTheLibrary()
    {
        LibraryViewModel viewModel = Open();

        viewModel.OpenCommand.Execute(Guid.NewGuid());

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void EditSavesTheNewTitleAndAuthor()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = " Dune Messiah ";

        viewModel.SaveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Dune Messiah", viewModel.SelectedTitle);
        Assert.Equal("Frank Herbert", viewModel.SelectedAuthor);
        Assert.Equal("Dune Messiah", Assert.Single(viewModel.Books).Title);
    }

    [Fact]
    public void CancelEditKeepsTheSavedBook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Changed";

        viewModel.CancelCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Dune", viewModel.SelectedTitle);
        Assert.Equal("Dune", Assert.Single(viewModel.Books).Title);
    }

    [Fact]
    public void KeepBookDoesNotRemoveIt()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.AskRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowConfirm);
        Assert.Equal("Delete this book?", viewModel.Heading);
        Assert.Equal("Folium deletes Dune from this device. You cannot undo this.", viewModel.ConfirmMessage);
        Assert.Equal("Dune", viewModel.SelectedTitle);

        viewModel.KeepBookCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowDetails);
        _ = Assert.Single(viewModel.Books);
    }

    [Fact]
    public void ConfirmRemoveDeletesTheBookPermanently()
    {
        (LibraryViewModel viewModel, string path) = OpenAtPath();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Neuromancer", "William Gibson");
        Guid removeId = viewModel.Books[0].Id;
        viewModel.OpenCommand.Execute(removeId);
        viewModel.AskRemoveCommand.Execute(parameter: null);

        viewModel.ConfirmRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowLibrary);
        Assert.Equal("Neuromancer", Assert.Single(viewModel.Books).Title);
        Assert.Equal("Neuromancer", Assert.Single(LibraryViewModel.Open(new FileBookStore(path)).Books).Title);
        Assert.DoesNotContain(viewModel.Books, book => book.Id == removeId);
    }

    [Fact]
    public void BackMovesFromConfirmDetailsAndEditorToThePreviousScreen()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.AskRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.GoBack());
        Assert.True(viewModel.ShowDetails);
        _ = Assert.Single(viewModel.Books);

        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Changed";
        Assert.True(viewModel.GoBack());
        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Dune", viewModel.SelectedTitle);

        Assert.True(viewModel.GoBack());
        Assert.True(viewModel.ShowLibrary);

        _ = viewModel.StartByHand("Neuromancer", "");
        Assert.True(viewModel.GoBack());
        Assert.True(viewModel.ShowLibrary);
        _ = Assert.Single(viewModel.Books);
        Assert.False(viewModel.GoBack());
    }

    [Fact]
    public void UnreadableLibraryDoesNotOfferChanges()
    {
        string path = NewPath();
        File.WriteAllText(path, "{");
        byte[] bytes = File.ReadAllBytes(path);

        LibraryViewModel viewModel = LibraryViewModel.Open(new FileBookStore(path));

        Assert.True(viewModel.ShowLoadError);
        Assert.False(viewModel.ShowLibrary);
        Assert.False(viewModel.IsEmpty);
        Assert.Equal("Folium could not open your library. The saved file is unchanged.", viewModel.LoadError);
        viewModel.AddByHandCommand.Execute(parameter: null);
        Assert.False(viewModel.ShowAddBook);
        Assert.False(viewModel.GoBack());
        Assert.Equal(bytes, File.ReadAllBytes(path));
    }

    [Fact]
    public void FailedEditKeepsTheEnteredTextAndTheSavedBook()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new FailOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Neuromancer";

        viewModel.SaveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowEditor);
        Assert.Equal("Neuromancer", viewModel.TitleInput);
        Assert.Equal("Folium could not save this book. The text is still in the form.", viewModel.SaveError);
        Assert.Equal("Dune", Assert.Single(viewModel.Books).Title);
    }

    [Fact]
    public void FailedSaveKeepsTheEnteredTextAndTheSavedBooks()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new FailOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        AddBookViewModel book = viewModel.StartByHand("Neuromancer", "William Gibson");

        book.SaveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowAddBook);
        Assert.Equal("Neuromancer", book.Title);
        Assert.Equal("William Gibson", book.Author);
        Assert.Equal("Folium could not save this book. The text is still in the form.", book.SaveError);
        Assert.Equal("Dune", Assert.Single(viewModel.Books).Title);
        Assert.Equal("Dune", Assert.Single(LibraryViewModel.Open(new FileBookStore(path)).Books).Title);
    }

    [Fact]
    public void EditScreenIsNamedEditBook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.EditCommand.Execute(parameter: null);

        Assert.Equal("Edit book", viewModel.Heading);
        Assert.True(viewModel.ShowEditor);
    }

    [Fact]
    public void EditWithoutABookStaysOnTheLibrary()
    {
        LibraryViewModel viewModel = Open();

        viewModel.EditCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void OpenIgnoresAValueThatIsNotABookId()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.OpenCommand.Execute(parameter: "Dune");

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void SaveFromTheLibraryDoesNotAddABook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.SaveCommand.Execute(parameter: null);

        Assert.Equal("Dune", Assert.Single(viewModel.Books).Title);
        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void AskRemoveWithoutABookStaysOnTheLibrary()
    {
        LibraryViewModel viewModel = Open();

        viewModel.AskRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void ConfirmRemoveWithoutABookStaysOnTheLibrary()
    {
        LibraryViewModel viewModel = Open();

        viewModel.ConfirmRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void FailedRemoveKeepsTheBookOnTheConfirmScreen()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new FailOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.AskRemoveCommand.Execute(parameter: null);

        viewModel.ConfirmRemoveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowConfirm);
        Assert.Equal("Folium could not remove this book.", viewModel.SaveError);
        Assert.Equal("Dune", Assert.Single(viewModel.Books).Title);
        Assert.Equal("Dune", Assert.Single(LibraryViewModel.Open(new FileBookStore(path)).Books).Title);
    }

    [Fact]
    public void TypingClearsAnInputError()
    {
        LibraryViewModel viewModel = OpenEditorWithInputError();

        viewModel.TitleInput = "Dune";

        Assert.Null(viewModel.InputError);
        Assert.Equal("Dune", viewModel.TitleInput);
    }

    [Fact]
    public void BackClearsAnInputError()
    {
        LibraryViewModel viewModel = OpenEditorWithInputError();

        Assert.True(viewModel.GoBack());

        Assert.Null(viewModel.InputError);
        Assert.True(viewModel.ShowDetails);
    }

    private LibraryViewModel OpenEditorWithInputError()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = " ";
        viewModel.SaveCommand.Execute(parameter: null);
        Assert.Equal("Enter a title.", viewModel.InputError);
        return viewModel;
    }

    [Fact]
    public void ScreenChangeNotifiesTheCommands()
    {
        LibraryViewModel viewModel = Open();
        int changes = 0;
        viewModel.AddByHandCommand.CanExecuteChanged += (_, _) => changes++;

        viewModel.AddByHandCommand.Execute(parameter: null);

        Assert.True(changes > 0);
        Assert.True(viewModel.ShowAddBook);
    }

    [Fact]
    public void TitleInputNotifiesTheView()
    {
        LibraryViewModel viewModel = Open();
        string? propertyName = null;
        viewModel.PropertyChanged += (_, args) => propertyName = args.PropertyName;

        viewModel.TitleInput = "Dune";

        Assert.Equal(nameof(LibraryViewModel.TitleInput), propertyName);
    }

    [Fact]
    public void NewBookStartsAsToRead()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        Assert.Equal("To read", Assert.Single(viewModel.ShownBooks).Status);
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        Assert.Equal("To read", viewModel.SelectedStatus);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(viewModel.Books).Status);
    }

    [Fact]
    public void DetailsChangeStatusAndRestartShowsIt()
    {
        (LibraryViewModel viewModel, string path) = OpenAtPath();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("finished");
        viewModel.Reading!.ConfirmDate();

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Finished", viewModel.SelectedStatus);
        LibraryViewModel reopened = LibraryViewModel.Open(new FileBookStore(path));
        reopened.OpenCommand.Execute(reopened.Books[0].Id);
        Assert.Equal("Finished", reopened.SelectedStatus);
        Assert.Equal("Finished", Assert.Single(reopened.ShownBooks).Status);
    }

    [Fact]
    public void FilterShowsBooksWithTheSelectedStatus()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Neuromancer", "William Gibson");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.SetStatusCommand.Execute("reading");
        Assert.True(viewModel.GoBack());

        viewModel.FilterCommand.Execute("reading");

        BookRow row = Assert.Single(viewModel.ShownBooks);
        Assert.Equal("Dune", row.Title);
        Assert.Equal("Frank Herbert", row.Author);
        Assert.Equal("Reading", row.Status);
        Assert.Equal(2, viewModel.Books.Count);
        Assert.Equal("Reading", viewModel.FilterLabel);
        Assert.True(viewModel.ShowFilterLabel);
        Assert.False(viewModel.ShowNoMatches);
        Assert.Null(viewModel.NoMatchMessage);
    }

    [Fact]
    public void FilterWithNoMatchesExplainsTheEmptyStatus()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.FilterCommand.Execute("finished");

        Assert.Empty(viewModel.ShownBooks);
        Assert.False(viewModel.IsEmpty);
        Assert.False(viewModel.ShowBooks);
        Assert.Null(viewModel.EmptyMessage);
        Assert.True(viewModel.ShowNoMatches);
        Assert.Equal("No books with this status.", viewModel.NoMatchMessage);
        Assert.Equal("Finished", viewModel.FilterLabel);
    }

    [Fact]
    public void AllFilterShowsEveryBook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Neuromancer", "William Gibson");
        viewModel.FilterCommand.Execute("finished");

        viewModel.FilterCommand.Execute("all");

        Assert.Equal(2, viewModel.ShownBooks.Count);
        Assert.Null(viewModel.FilterLabel);
        Assert.False(viewModel.ShowFilterLabel);
        Assert.False(viewModel.ShowNoMatches);
    }

    [Fact]
    public void UnknownFilterKeepsTheCurrentList()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.FilterCommand.Execute("reading");

        viewModel.FilterCommand.Execute("started");

        Assert.Empty(viewModel.ShownBooks);
        Assert.Equal("Reading", viewModel.FilterLabel);
    }

    [Fact]
    public void StatusCommandWithoutTextKeepsTheSavedStatus()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute(parameter: null);

        Assert.Equal("To read", viewModel.SelectedStatus);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(viewModel.Books).Status);
        Assert.True(viewModel.ShowDetails);
        Assert.Null(viewModel.SaveError);
    }

    [Fact]
    public void UnknownStatusCommandKeepsTheSavedStatus()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("started");

        Assert.Equal("To read", viewModel.SelectedStatus);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(viewModel.Books).Status);
        Assert.True(viewModel.ShowDetails);
        Assert.Null(viewModel.SaveError);
    }

    [Fact]
    public void SetStatusFromTheLibraryDoesNothing()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.SetStatusCommand.Execute("finished");

        Assert.True(viewModel.ShowLibrary);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(viewModel.Books).Status);
    }

    [Fact]
    public void FailedStatusChangeStaysOnDetails()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new FailOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("finished");
        viewModel.Reading!.ConfirmDate();

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("To read", viewModel.SelectedStatus);
        Assert.Equal("Folium could not save this status.", viewModel.SaveError);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(LibraryViewModel.Open(new FileBookStore(path)).Books).Status);
    }

    [Fact]
    public void MissingBookDuringStatusChangeReturnsToTheLibrary()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new MissingOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("reading");

        Assert.True(viewModel.ShowLibrary);
        Assert.Equal("Folium could not find that book.", viewModel.SaveError);
        Assert.Equal(ReadingStatus.ToRead, Assert.Single(viewModel.Books).Status);
    }

    [Fact]
    public void EditKeepsTheReadingStatusOnTheDetailsScreen()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.SetStatusCommand.Execute("reading");
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Dune Messiah";

        viewModel.SaveCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Reading", viewModel.SelectedStatus);
        Assert.Equal("Dune Messiah", viewModel.SelectedTitle);
        Assert.Equal(ReadingStatus.Reading, Assert.Single(viewModel.Books).Status);
    }

    [Fact]
    public void SearchMatchesTrimmedCaseInsensitiveTitleAndAuthorText()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Neuromancer", "William Gibson");

        viewModel.Add.Find.Query = "  fRaNk  ";

        BookRow row = Assert.Single(viewModel.Add.Find.Saved);
        Assert.Equal("Dune", row.Title);
        Assert.Equal("Frank Herbert", row.Author);
    }

    [Fact]
    public void SearchIgnoresDiacriticsInComposedAndDecomposedText()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Café", "José Saramago");

        viewModel.Add.Find.Query = "cafe\u0301";

        BookRow row = Assert.Single(viewModel.Add.Find.Saved);
        Assert.Equal("Café", row.Title);

        viewModel.Add.Find.Query = "jose";

        Assert.Equal("Café", Assert.Single(viewModel.Add.Find.Saved).Title);
    }

    [Fact]
    public void StatusFilterStaysAfterEditing()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Dune Messiah", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.SetStatusCommand.Execute("reading");
        Assert.True(viewModel.GoBack());
        viewModel.FilterCommand.Execute("reading");

        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Dune: The Desert Planet";
        viewModel.SaveCommand.Execute(parameter: null);
        Assert.True(viewModel.GoBack());

        Assert.Equal("Reading", viewModel.FilterLabel);
        Assert.Equal("Dune: The Desert Planet", Assert.Single(viewModel.ShownBooks).Title);
    }

    [Fact]
    public void SearchResultsUseTitleThenLocalIdAndCanSortByAuthorDescending()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        Add(viewModel, "Dune", "Isaac Asimov");
        Add(viewModel, "Foundation", "Isaac Asimov");

        Assert.Equal(viewModel.Books.OrderBy(book => book.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(book => book.Id).Select(book => book.Id), viewModel.ShownBooks.Select(book => book.Id));
        viewModel.SortCommand.Execute("unknown");
        viewModel.SortCommand.Execute("title-asc");

        viewModel.SortCommand.Execute("title-desc");

        Assert.Equal(viewModel.Books.OrderByDescending(book => book.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(book => book.Id).Select(book => book.Id), viewModel.ShownBooks.Select(book => book.Id));

        viewModel.SortCommand.Execute("author-asc");

        Assert.Equal(viewModel.Books.OrderBy(book => book.Author, StringComparer.OrdinalIgnoreCase)
            .ThenBy(book => book.Id).Select(book => book.Id), viewModel.ShownBooks.Select(book => book.Id));

        viewModel.SortCommand.Execute("author-desc");

        Assert.Equal(viewModel.Books.OrderByDescending(book => book.Author, StringComparer.OrdinalIgnoreCase)
            .ThenBy(book => book.Id).Select(book => book.Id), viewModel.ShownBooks.Select(book => book.Id));
    }

    [Fact]
    public void SearchNoMatchesIsDifferentFromAnEmptyLibraryAndCanBeCleared()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        FindViewModel find = viewModel.Add.Find;
        find.Query = "missing";

        Assert.True(find.HasNoSaved);
        Assert.False(viewModel.IsEmpty);

        find.ClearCommand.Execute(parameter: null);

        Assert.Equal("", find.Query);
        Assert.False(find.HasNoSaved);
        Assert.True(viewModel.ShowBooks);

        find.Query = "   ";

        Assert.Empty(find.Saved);
        Assert.False(find.HasNoSaved);
    }

    [Fact]
    public void SearchResultsRefreshAfterAddEditStatusChangeAndDelete()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.Add.Find.Query = "dune";

        Add(viewModel, "Dune Messiah", "Frank Herbert");

        Assert.Equal(2, viewModel.Add.Find.Saved.Count);
        Guid editedId = viewModel.Books.Single(book => string.Equals(book.Title, "Dune Messiah", StringComparison.Ordinal)).Id;
        viewModel.OpenCommand.Execute(editedId);
        viewModel.EditCommand.Execute(parameter: null);
        viewModel.TitleInput = "Messiah";
        viewModel.SaveCommand.Execute(parameter: null);
        Assert.Equal("Dune", Assert.Single(viewModel.Add.Find.Saved).Title);
        Assert.True(viewModel.GoBack());

        viewModel.OpenCommand.Execute(viewModel.Books.Single(book => string.Equals(book.Title, "Dune", StringComparison.Ordinal)).Id);
        viewModel.SetStatusCommand.Execute("reading");
        Assert.Equal(ReadingStatus.Reading, viewModel.Books.Single(book => string.Equals(book.Title, "Dune", StringComparison.Ordinal)).Status);
        Assert.True(viewModel.GoBack());
        viewModel.FilterCommand.Execute("reading");
        Assert.Equal("Dune", Assert.Single(viewModel.ShownBooks).Title);

        viewModel.OpenCommand.Execute(viewModel.Books.Single(book => string.Equals(book.Title, "Dune", StringComparison.Ordinal)).Id);
        viewModel.AskRemoveCommand.Execute(parameter: null);
        viewModel.ConfirmRemoveCommand.Execute(parameter: null);

        Assert.Empty(viewModel.Add.Find.Saved);
        Assert.Empty(viewModel.ShownBooks);
        Assert.True(viewModel.ShowNoMatches);
        _ = Assert.Single(viewModel.Books);
    }

    [Fact]
    public void SortFoldsDiacriticsThenUsesOriginalTextAndLocalId()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Zola", "Ann");
        Add(viewModel, "Émile", "Émile");
        Add(viewModel, "dune", "Frank Herbert");
        Add(viewModel, "Dune", "Isaac Asimov");
        Add(viewModel, "Čapek", "Karel");

        Assert.Equal(["Čapek", "Dune", "dune", "Émile", "Zola"], Titles(viewModel));

        viewModel.SortCommand.Execute("title-desc");

        Assert.Equal(["Zola", "Émile", "Dune", "dune", "Čapek"], Titles(viewModel));

        viewModel.SortCommand.Execute("author-asc");

        Assert.Equal(["Ann", "Émile", "Frank Herbert", "Isaac Asimov", "Karel"], Authors(viewModel));

        Guid[] duneIds = [.. viewModel.Books.Where(book => string.Equals(book.Title, "Dune", StringComparison.Ordinal)).Select(book => book.Id).Order()];
        viewModel.SortCommand.Execute("title-asc");
        Assert.Equal(duneIds, viewModel.ShownBooks.Where(row => string.Equals(row.Title, "Dune", StringComparison.Ordinal)).Select(row => row.Id));
    }

    [Fact]
    public void StatusFilterKeepsTheSelectedSort()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Zola", "Émile");
        Add(viewModel, "Čapek", "Karel");
        Add(viewModel, "Cesta", "Ann");
        Add(viewModel, "Émile", "Zed");
        foreach (string title in new[] { "Zola", "Čapek", "Cesta" })
        {
            viewModel.OpenCommand.Execute(viewModel.Books.Single(book => string.Equals(book.Title, title, StringComparison.Ordinal)).Id);
            viewModel.SetStatusCommand.Execute("reading");
            Assert.True(viewModel.GoBack());
        }

        viewModel.FilterCommand.Execute("reading");
        viewModel.SortCommand.Execute("author-asc");

        Assert.Equal(["Cesta", "Zola", "Čapek"], Titles(viewModel));
    }

    [Fact]
    public void InvalidSearchTextDoesNotThrowAndDoesNotHideBooks()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.Add.Find.Query = "\uD800dune";

        Assert.Equal("Dune", Assert.Single(viewModel.Add.Find.Saved).Title);

        viewModel.Add.Find.Query = "\uD800";

        Assert.Equal("Dune", Assert.Single(viewModel.Add.Find.Saved).Title);
    }

    [Fact]
    public void SearchRemovesSpacingAndEnclosingMarks()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "ka\u093e", "o\u20DDn");

        viewModel.Add.Find.Query = "ka";

        Assert.Equal("ka\u093e", Assert.Single(viewModel.Add.Find.Saved).Title);

        viewModel.Add.Find.Query = "on";

        Assert.Equal("o\u20DDn", Assert.Single(viewModel.Add.Find.Saved).Author);
    }

    [Fact]
    public void MarkOnlyQueryDoesNotHideBooks()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.Add.Find.Query = "\u0301";

        Assert.Equal("Dune", Assert.Single(viewModel.Add.Find.Saved).Title);
    }

    [Fact]
    public void BackClosesTheTopLibraryLayerFirst()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        viewModel.ShowLibraryMenuCommand.Execute(parameter: null);
        Assert.True(viewModel.ShowLibraryMenu);
        Assert.True(viewModel.GoBack());
        Assert.False(viewModel.ShowLibraryMenu);

        viewModel.ToggleFilterSheetCommand.Execute(parameter: null);
        Assert.True(viewModel.ShowFilterSheet);
        Assert.True(viewModel.GoBack());
        Assert.False(viewModel.ShowFilterSheet);

        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void BackCancelsTheShelfChecklistBeforeLeavingBookDetails()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");
        ShelvesViewModel shelves = viewModel.ShelfState!;
        shelves.ShelfNameInput = "Favourites";
        shelves.CreateShelfCommand.Execute(parameter: null);
        Shelf shelf = Assert.Single(shelves.Shelves);
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);
        viewModel.OpenShelfChecklistCommand.Execute(parameter: null);
        shelves.ToggleMembershipCommand.Execute(shelf.Id);

        Assert.True(shelves.ShowChecklist);
        Assert.Contains(shelf.Id, shelves.SelectedShelfIds);

        Assert.True(viewModel.GoBack());

        Assert.True(viewModel.ShowDetails);
        Assert.False(shelves.ShowChecklist);
        Assert.Empty(shelves.SelectedShelfIds);
        Assert.Empty(Assert.Single(viewModel.Books).ShelfIds);
        Assert.True(viewModel.GoBack());
        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void BackCancelsShelfDeletionConfirmation()
    {
        LibraryViewModel viewModel = Open();
        ShelvesViewModel shelves = viewModel.ShelfState!;
        shelves.ShelfNameInput = "Favourites";
        shelves.CreateShelfCommand.Execute(parameter: null);
        Shelf shelf = Assert.Single(shelves.Shelves);
        shelves.AskDeleteShelfCommand.Execute(shelf.Id);

        Assert.True(shelves.ShowDeleteConfirmation);

        Assert.True(viewModel.GoBack());

        Assert.True(viewModel.ShowLibrary);
        Assert.False(shelves.ShowDeleteConfirmation);
        Assert.Equal(shelf, Assert.Single(shelves.Shelves));
    }

    [Fact]
    public void BackClosesTheShelfPicker()
    {
        LibraryViewModel viewModel = Open();
        viewModel.ToggleShelfPickerCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowShelfPicker);

        Assert.True(viewModel.GoBack());

        Assert.True(viewModel.ShowLibrary);
        Assert.False(viewModel.ShowShelfPicker);
    }

    [Fact]
    public void BackFromBackupReturnsToTheLibrary()
    {
        LibraryViewModel viewModel = Open();

        viewModel.ShowBackupCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowBackup);
        Assert.True(viewModel.GoBack());
        Assert.False(viewModel.ShowBackup);
        Assert.True(viewModel.ShowLibrary);
    }

    [Fact]
    public void OpenSnackbarOpensTheSavedBook()
    {
        LibraryViewModel viewModel = Open();
        Add(viewModel, "Dune", "Frank Herbert");

        Assert.Equal("Dune is saved in your library.", viewModel.SnackbarMessage);
        Assert.True(viewModel.OpenSnackbarCommand.CanExecute(parameter: null));
        viewModel.OpenSnackbarCommand.Execute(parameter: null);

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Dune", viewModel.SelectedTitle);
        Assert.False(viewModel.ShowSnackbar);
    }

    private static string[] Titles(LibraryViewModel viewModel)
    {
        return [.. viewModel.ShownBooks.Select(row => row.Title)];
    }

    private static string[] Authors(LibraryViewModel viewModel)
    {
        return [.. viewModel.ShownBooks.Select(row => row.Author)];
    }

    private LibraryViewModel Open()
    {
        return OpenAtPath().ViewModel;
    }

    private (LibraryViewModel ViewModel, string Path) OpenAtPath()
    {
        string path = NewPath();
        return (LibraryViewModel.Open(new FileBookStore(path)), path);
    }

    private string NewPath()
    {
        string directory = Path.Combine(Path.GetTempPath(), "folium-" + Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        _directories.Add(directory);
        return Path.Combine(directory, "library.json");
    }

    private static void Add(LibraryViewModel viewModel, string title, string author)
    {
        viewModel.AddByHand(title, author);
    }

    private sealed class MissingOnSecondWriteStore(IBookStore store) : IBookStore
    {
        private int _writes;

        public LibrarySnapshot Read()
        {
            return store.Read();
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _writes++;
            if (_writes > 1)
            {
                throw new MissingBookException(snapshot.Books[0].Id);
            }

            store.Replace(snapshot);
        }
    }

    private sealed class FailOnSecondWriteStore(IBookStore store) : IBookStore
    {
        private int _writes;

        public LibrarySnapshot Read()
        {
            return store.Read();
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _writes++;
            if (_writes > 1)
            {
                throw new LibraryStoreException("Folium could not write the library file.");
            }

            store.Replace(snapshot);
        }
    }
}
