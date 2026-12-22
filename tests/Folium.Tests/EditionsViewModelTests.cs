using Folium.Search;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class EditionsViewModelTests
{
    [Theory]
    [InlineData(604, 592, "604")]
    [InlineData(null, 592, "592")]
    [InlineData(null, null, "")]
    public async Task ThePageCountIsTheEditionsElseTheMedianElseEmpty(int? edition, int? median, string expected)
    {
        FakeOpenLibrary provider = new();
        provider.Works = [provider.Works[0] with { Pages = median }];
        provider.Editions = [FakeOpenLibrary.English with { Pages = edition }];

        AddBookViewModel book = await StackScreen.Open(provider).ChooseResultAsync().ConfigureAwait(true);

        Assert.Equal(expected, book.PagesText);
    }

    [Fact]
    public async Task AResultWithoutASuggestedEditionStartsWithTheEditions()
    {
        FakeOpenLibrary provider = new();
        provider.Works = [provider.Works[0] with { Suggested = null }];
        LibraryViewModel library = StackScreen.Open(provider);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        Assert.Equal((true, false, "Editions"), (book.ShowEditions, book.ShowForm, library.Heading));

        Assert.True(library.GoBack());

        Assert.True(library.ShowFind);
        Assert.Null(library.Add.Book);
        _ = Assert.Single(library.Add.Find.Results);
    }

    [Fact]
    public async Task AnotherEditionReplacesTheSuggestedOne()
    {
        LibraryViewModel library = StackScreen.Open(new FakeOpenLibrary());
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);
        book.ChooseEditionCommand.Execute(parameter: null);
        EditionsViewModel editions = book.Editions!;
        Assert.Equal([true, false], editions.Shown.Select(edition => edition.IsCurrent));

        editions.ChooseCommand.Execute(editions.Shown[1].Edition);

        Assert.True(book.ShowForm);
        Assert.Equal(("Duna", "592", "Czech, 2006", "Baronet"), (book.Title, book.PagesText, book.EditionLabel, book.EditionPublisher));
    }

    [Fact]
    public async Task TheLanguageFiltersTheLoadedEditionsAndShowMoreStays()
    {
        FakeOpenLibrary provider = new() { HasAnotherPage = true };
        AddBookViewModel book = await StackScreen.Open(provider).ChooseResultAsync().ConfigureAwait(true);
        book.ChooseEditionCommand.Execute(parameter: null);
        EditionsViewModel editions = book.Editions!;
        Assert.Equal(["All", "Czech", "English"], editions.Languages.Select(language => language.Name), StringComparer.Ordinal);

        editions.FilterCommand.Execute("Czech");

        Assert.Equal(["Duna"], editions.Shown.Select(edition => edition.Edition.Title), StringComparer.Ordinal);
        Assert.Equal("Czech", Assert.Single(editions.Languages, language => language.IsSelected).Name);
        Assert.True(editions.CanShowMore);
        await editions.ShowMoreAsync().ConfigureAwait(true);
        Assert.Equal("editions /works/OL1W 2", provider.Requests[^1]);
        Assert.Equal(["Duna", "Duna"], editions.Shown.Select(edition => edition.Edition.Title), StringComparer.Ordinal);
        editions.FilterCommand.Execute("All");
        Assert.Equal(4, editions.Shown.Count);
    }

    [Theory]
    [MemberData(nameof(FindViewModelTests.Failures), MemberType = typeof(FindViewModelTests))]
    public async Task AFailedEditionCanBeRetriedOrReplacedByHand(string message, bool isOffline)
    {
        FakeOpenLibrary provider = new();
        LibraryViewModel library = StackScreen.Open(provider);
        SearchResult result = await library.FindResultAsync().ConfigureAwait(true);
        provider.Failure = new SearchException(message) { IsOffline = isOffline };
        library.Add.AddResultCommand.Execute(result);
        AddBookViewModel book = library.Add.Book!;
        Assert.Equal((true, isOffline, false), (book.Loading.HasFailed, book.Loading.IsOffline, book.ShowForm));

        book.RetryCommand.Execute(parameter: null);
        Assert.Equal(2, provider.Requests.Count(request => string.Equals(request, "edition /books/OL1M", StringComparison.Ordinal)));
        book.AddByHandCommand.Execute(parameter: null);

        Assert.Equal((true, true, false), (book.ShowForm, book.ShowFields, book.Loading.HasFailed));
        Assert.Equal(("Dune", "Frank Herbert", "Add by hand"), (book.Title, book.Author, library.Heading));
        book.SaveCommand.Execute(parameter: null);
        Assert.Null(Assert.Single(library.Books).Metadata);
    }

    [Theory]
    [MemberData(nameof(FindViewModelTests.Failures), MemberType = typeof(FindViewModelTests))]
    public async Task AFailedEditionListCanBeRetriedOrReplacedByHand(string message, bool isOffline)
    {
        FakeOpenLibrary provider = new();
        provider.Works = [provider.Works[0] with { Suggested = null }];
        LibraryViewModel library = StackScreen.Open(provider);
        SearchResult result = await library.FindResultAsync().ConfigureAwait(true);
        provider.Failure = new SearchException(message) { IsOffline = isOffline };
        library.Add.AddResultCommand.Execute(result);
        AddBookViewModel book = library.Add.Book!;
        Assert.Equal((true, isOffline, false), (book.Editions!.Online.HasFailed, book.Editions.Online.IsOffline, book.Editions.HasNone));
        provider.Failure = null;
        book.Editions.RetryCommand.Execute(parameter: null);
        Assert.Equal(2, book.Editions.Shown.Count);

        book.AddByHandCommand.Execute(parameter: null);

        Assert.Equal(("Dune", "Frank Herbert", true, false), (book.Title, book.Author, book.ShowForm, book.ShowEditions));
    }

    [Fact]
    public async Task AWorkWithoutEditionsSaysSo()
    {
        FakeOpenLibrary provider = new() { Editions = [] };
        provider.Works = [provider.Works[0] with { Suggested = null }];

        AddBookViewModel book = await StackScreen.Open(provider).ChooseResultAsync().ConfigureAwait(true);

        Assert.True(book.Editions!.HasNone);
        Assert.False(book.Editions.HasLanguages);
    }

    [Fact]
    public async Task AnEditionWithoutTitleAndAuthorAsksForThem()
    {
        FakeOpenLibrary provider = new();
        provider.Works = [provider.Works[0] with { Title = "", Authors = "" }];
        provider.Editions = [FakeOpenLibrary.English with { Title = "", Authors = "" }];
        LibraryViewModel library = StackScreen.Open(provider);
        library.Covers.Answer(keepCovers: false);
        AddBookViewModel book = await library.ChooseResultAsync().ConfigureAwait(true);

        book.SaveCommand.Execute(parameter: null);

        Assert.Equal(("Enter a title and an author.", true), (book.InputError, book.ShowFields));
        Assert.Empty(library.Books);
        (book.Title, book.Author) = ("A title", "An author");
        Assert.Equal("", book.InputError);
        book.SaveCommand.Execute(parameter: null);
        Assert.Equal("A title", Assert.Single(library.Books).Title);
    }

    [Fact]
    public async Task AnUnexpectedErrorIsAFailureAndNotAnEmptyForm()
    {
        FakeOpenLibrary provider = new();
        LibraryViewModel library = StackScreen.Open(provider);
        SearchResult result = await library.FindResultAsync().ConfigureAwait(true);
        provider.Failure = new InvalidOperationException("The provider identifier is invalid.");

        library.Add.AddResultCommand.Execute(result);

        AddBookViewModel book = library.Add.Book!;
        Assert.Equal((true, false, false), (book.Loading.HasFailed, book.Loading.IsOffline, book.ShowForm));
        Assert.Equal("Folium could not read the answer from Open Library. Try again.", book.Loading.Failure);
        await library.Add.Find.SearchAsync().ConfigureAwait(true);
        Assert.Equal((true, false), (library.Add.Find.Online.HasFailed, library.Add.Find.HasNoResults));
    }

    [Fact]
    public async Task LeavingTheBookStopsItsRequest()
    {
        FakeOpenLibrary provider = new();
        LibraryViewModel library = StackScreen.Open(provider);
        SearchResult result = await library.FindResultAsync().ConfigureAwait(true);
        provider.Gate = new TaskCompletionSource();
        library.Add.AddResultCommand.Execute(result);
        AddBookViewModel book = library.Add.Book!;
        Assert.True(book.Loading.IsBusy);
        book.SaveCommand.Execute(parameter: null);
        Assert.Empty(library.Books);

        Assert.True(library.GoBack());
        provider.Gate.SetResult();

        Assert.False(book.Loading.IsBusy);
        Assert.Equal((true, ""), (library.ShowFind, book.Title));
    }
}
