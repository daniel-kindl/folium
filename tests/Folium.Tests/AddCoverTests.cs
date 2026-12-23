using System.Net;
using Folium.Books;
using Folium.Search;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class AddCoverTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("folium-add-cover-").FullName;

    private string LibraryPath => Path.Combine(_directory, "library.json");

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task BackFromTheQuestionReturnsToTheBookAndSavesNothing()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);

        book.SaveCommand.Execute(parameter: null);
        Assert.True(book.Cover.IsAsking);
        Assert.True(library.GoBack());

        Assert.Equal((false, true, false), (book.Cover.IsAsking, library.ShowAddBook, library.Covers.IsAnswered));
        Assert.Empty(library.Books);
        Assert.False(File.Exists(LibraryPath));
        book.SaveCommand.Execute(parameter: null);
        Assert.True(book.Cover.IsAsking);
    }

    [Fact]
    public async Task KeptCoversAreSavedAndTheQuestionIsNotAskedAgain()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SaveCommand.Execute(parameter: null);

        book.Cover.KeepCommand.Execute(parameter: null);

        Assert.True(library.ShowSnackbar);
        LibraryViewModel restarted = Open(new FakeOpenLibrary());
        Assert.Equal([1, 2, 3], CoverOf(Assert.Single(restarted.Books)));
        await AddResultAsync(restarted).ConfigureAwait(true);
        Assert.Equal(2, restarted.Books.Count);
        Assert.All(restarted.Books, saved => Assert.Equal([1, 2, 3], CoverOf(saved)));
    }

    [Fact]
    public async Task WithoutKeptCoversNoImageIsWritten()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SaveCommand.Execute(parameter: null);

        book.Cover.DeclineCommand.Execute(parameter: null);

        LibraryViewModel restarted = Open(new FakeOpenLibrary());
        await AddResultAsync(restarted).ConfigureAwait(true);
        Assert.Equal(2, restarted.Books.Count);
        Assert.All(restarted.Books, saved => Assert.Empty(CoverOf(saved)));
        Assert.False(Directory.Exists(LibraryPath + ".covers") && Directory.EnumerateFiles(LibraryPath + ".covers").Any());
    }

    [Fact]
    public async Task AChangedSettingAppliesToLaterBooksOnly()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        library.Covers.KeepsCovers = true;
        await AddResultAsync(library).ConfigureAwait(true);

        library.Covers.KeepsCovers = false;
        await AddResultAsync(library).ConfigureAwait(true);

        Assert.Equal([3, 0], Open(new FakeOpenLibrary()).Books.Select(book => CoverOf(book).Length));
    }

    [Fact]
    public async Task ABookWithoutACoverAsksNothing()
    {
        FakeOpenLibrary provider = new();
        provider.Works = [provider.Works[0] with { Suggested = FakeOpenLibrary.Czech }];
        LibraryViewModel library = Open(provider);

        await AddResultAsync(library).ConfigureAwait(true);
        library.AddByHand("Emma", "Jane Austen");

        Assert.Equal(2, library.Books.Count);
        Assert.False(library.Covers.IsAnswered);
        Assert.Empty(provider.Covers);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("offline")]
    [InlineData("dropped")]
    public async Task ABookIsSavedWithoutACoverThatDoesNotLoad(string failure)
    {
        FakeOpenLibrary provider = failure switch
        {
            "offline" => new() { CoverFailure = new SearchException("Could not reach Open Library.") { IsOffline = true } },
            "dropped" => new() { CoverFailure = new WebException("The connection dropped.") },
            _ => new() { Cover = null },
        };
        LibraryViewModel library = Open(provider);
        library.Covers.Answer(keepCovers: true);

        await AddResultAsync(library).ConfigureAwait(true);

        Assert.True(library.ShowSnackbar);
        Assert.Empty(CoverOf(Assert.Single(Open(new FakeOpenLibrary()).Books)));
    }

    [Fact]
    public async Task ASaveWaitsForTheCoverAndASecondTapAddsNothing()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        LibraryViewModel library = Open(provider);
        library.Covers.Answer(keepCovers: true);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);

        book.SaveCommand.Execute(parameter: null);
        book.SaveCommand.Execute(parameter: null);
        Assert.True(book.Cover.IsLoading);
        Assert.Empty(library.Books);
        await OpenAsync(provider.CoverGate).ConfigureAwait(true);

        await WaitForABookAsync(library).ConfigureAwait(true);
        Assert.Equal([1, 2, 3], CoverOf(Assert.Single(library.Books)));
        Assert.Equal([42], provider.Covers);
    }

    [Fact]
    public async Task BackDuringTheWaitSavesNothing()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        LibraryViewModel library = Open(provider);
        library.Covers.Answer(keepCovers: true);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SaveCommand.Execute(parameter: null);

        Assert.True(library.GoBack());
        Assert.Equal((false, true), (book.Cover.IsLoading, library.ShowAddBook));
        book.SaveCommand.Execute(parameter: null);
        await OpenAsync(provider.CoverGate).ConfigureAwait(true);

        await WaitForABookAsync(library).ConfigureAwait(true);
        _ = Assert.Single(library.Books);
    }

    [Fact]
    public async Task ALeftBookIsNotSavedWhenItsCoverArrives()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        LibraryViewModel library = Open(provider);
        library.Covers.Answer(keepCovers: true);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SaveCommand.Execute(parameter: null);

        Assert.True(library.GoBack());
        Assert.True(library.GoBack());
        await OpenAsync(provider.CoverGate).ConfigureAwait(true);

        Assert.True(library.ShowFind);
        Assert.Empty(library.Books);
        Assert.Equal([42], provider.CanceledCovers);
    }

    [Fact]
    public async Task AFinishedBookGetsBothQuestionsAndBackSavesNothing()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SelectStatusCommand.Execute(ReadingStatus.Finished);
        book.SaveCommand.Execute(parameter: null);
        Assert.Equal((true, false), (book.Cover.IsAsking, library.Reading!.HasSheet));

        book.Cover.KeepCommand.Execute(parameter: null);
        Assert.Equal((false, true), (book.Cover.IsAsking, library.Reading.HasSheet));
        Assert.True(library.GoBack());
        Assert.True(library.ShowAddBook);
        Assert.Empty(library.Books);

        book.SaveCommand.Execute(parameter: null);
        library.Reading.ConfirmDate();
        Book saved = Assert.Single(library.Books);
        Assert.Equal(ReadingStatus.Finished, saved.Status);
        Assert.Equal([1, 2, 3], CoverOf(saved));
    }

    [Fact]
    public async Task TheAnswerIsNotInTheLibraryOrTheBackup()
    {
        LibraryViewModel library = Open(new FakeOpenLibrary());
        library.Covers.Answer(keepCovers: true);
        await AddResultAsync(library).ConfigureAwait(true);

        Assert.DoesNotContain("keepCover", library.CreateBackup(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("keepCover", await File.ReadAllTextAsync(LibraryPath, TestContext.Current.CancellationToken).ConfigureAwait(true), StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] CoverOf(Book book)
    {
        return book.Metadata!.Cover.ToArray();
    }

    private static async Task AddResultAsync(LibraryViewModel library)
    {
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.SaveCommand.Execute(parameter: null);
    }

    /// <summary>Answers the waiting covers and lets the code after them run.</summary>
    /// <param name="gate">The gate of the covers.</param>
    private static async Task OpenAsync(TaskCompletionSource gate)
    {
        gate.SetResult();
        await Task.Delay(50, TestContext.Current.CancellationToken).ConfigureAwait(true);
    }

    /// <summary>Waits for the save, which can take longer on a busy machine.</summary>
    /// <param name="library">The library that saves the book.</param>
    private static async Task WaitForABookAsync(LibraryViewModel library)
    {
        for (int attempt = 0; attempt < 100 && library.Books.Count == 0; attempt++)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }

    private LibraryViewModel Open(FakeOpenLibrary provider)
    {
        return LibraryViewModel.Open(new FileBookStore(LibraryPath), provider, covers: new CoverSettingsFile(Path.Combine(_directory, "covers.json")));
    }
}
