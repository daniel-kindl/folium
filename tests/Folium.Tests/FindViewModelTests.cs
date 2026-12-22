using System.Globalization;
using System.Net;
using Folium.Books;
using Folium.Search;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class FindViewModelTests
{
    private const int FULL_RAW_PAGE = 20;

    /// <summary>The kinds of failure: the message, and whether there is no connection.</summary>
    public static TheoryData<string, bool> Failures => new()
    {
        { "Could not reach Open Library.", true },
        { "Open Library took too long to answer.", false },
        { "Open Library did not answer.", false },
    };

    [Fact]
    public void TypingSearchesAllSavedBooksAndSendsNothing()
    {
        FakeOpenLibrary provider = new();
        LibraryViewModel library = StackScreen.Open(provider, new Book(Guid.NewGuid(), "Dune", "Frank Herbert"), new Book(Guid.NewGuid(), "Emma", "Jane Austen"));
        library.FilterCommand.Execute("finished");
        library.ShelfState!.SelectFilterCommand.Execute(StackScreen.ShelfId);
        library.FindOrAddCommand.Execute(parameter: null);
        FindViewModel find = library.Add.Find;

        foreach (string text in new[] { "h", "he", "her", "herb" })
        {
            find.Query = text;
        }

        Assert.Equal("Dune", Assert.Single(find.Saved).Title);
        Assert.Equal((true, false), (find.HasSaved, find.HasNoSaved));
        Assert.Equal("Search Open Library for “herb”", find.SubmitLabel);
        Assert.Empty(provider.Requests);
    }

    [Fact]
    public async Task EachSubmitSendsOneRequest()
    {
        FakeOpenLibrary provider = new();
        FindViewModel find = new(provider) { Query = "  Dune " };
        Assert.True(find.CanSubmit);

        await find.SearchAsync();

        Assert.Equal(["search Dune 1"], provider.Requests);
        Assert.Equal("Dune, Frank Herbert, 1965, English", Assert.Single(find.Results).AccessibleName);
        Assert.Equal((false, false, false), (find.CanSubmit, find.CanShowMore, find.HasNoResults));
        await find.SearchAsync();
        Assert.Equal(["search Dune 1", "search Dune 1"], provider.Requests);
        _ = Assert.Single(find.Results);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankTextSendsNothing(string text)
    {
        FakeOpenLibrary provider = new();
        FindViewModel find = new(provider) { Query = text };

        await find.SearchAsync();
        await find.ShowMoreAsync();
        find.RetryCommand.Execute(parameter: null);

        Assert.Empty(provider.Requests);
        Assert.Equal((false, false, false), (find.CanSubmit, find.WasSubmitted, find.HasNoSaved));
    }

    [Fact]
    public async Task ShowMoreAddsTheNextPageUnderTheResults()
    {
        FakeOpenLibrary provider = new() { HasAnotherPage = true };
        FindViewModel find = new(provider) { Query = "Dune" };
        await find.SearchAsync();
        SearchResult first = Assert.Single(find.Results);
        provider.HasAnotherPage = false;

        await find.ShowMoreAsync();

        Assert.Equal(["search Dune 1", "search Dune 2"], provider.Requests);
        Assert.Equal(2, find.Results.Count);
        Assert.Same(first, find.Results[0]);
        Assert.False(find.CanShowMore);
    }

    [Fact]
    public async Task AFailedNextPageKeepsTheResultsAndCanBeRetried()
    {
        FakeOpenLibrary provider = new() { HasAnotherPage = true };
        FindViewModel find = new(provider) { Query = "Dune" };
        await find.SearchAsync();
        provider.Failure = new SearchException("Open Library did not answer.");

        await find.ShowMoreAsync();

        _ = Assert.Single(find.Results);
        Assert.Equal((true, false), (find.Online.HasFailed, find.CanShowMore));
        provider.Failure = null;
        await find.Online.RetryAsync();
        Assert.Equal("search Dune 2", provider.Requests[^1]);
        Assert.Equal(2, find.Results.Count);
        Assert.False(find.Online.HasFailed);
    }

    [Fact]
    public async Task TypingRemovesTheResultsAndTheLateAnswer()
    {
        FakeOpenLibrary provider = new();
        FindViewModel find = new(provider) { Query = "Dune" };
        await find.SearchAsync();
        find.Query = "Dun";
        Assert.Empty(find.Results);
        Assert.True(find.CanSubmit);
        provider.Gate = new TaskCompletionSource();
        Task searching = find.SearchAsync();
        Assert.True(find.Online.IsBusy);

        find.Query = "Du";
        provider.Gate.SetResult();
        await searching.ConfigureAwait(true);

        Assert.Empty(find.Results);
        Assert.Equal((false, false, false), (find.Online.IsBusy, find.Online.HasFailed, find.WasSubmitted));
    }

    [Theory]
    [MemberData(nameof(Failures))]
    public async Task AFailureKeepsTheTextAndTheSavedMatchesAndCanBeRetried(string message, bool isOffline)
    {
        FakeOpenLibrary provider = new() { Failure = new SearchException(message) { IsOffline = isOffline } };
        LibraryViewModel library = StackScreen.Open(provider, new Book(Guid.NewGuid(), "Dune", "Frank Herbert"));
        library.FindOrAddCommand.Execute(parameter: null);
        FindViewModel find = library.Add.Find;
        find.Query = "Dune";

        await find.SearchAsync();

        Assert.Equal("Dune", find.Query);
        _ = Assert.Single(find.Saved);
        Assert.Equal(isOffline ? "You are offline. Your library still works." : message, find.Online.Failure);
        Assert.Equal((true, isOffline), (find.Online.HasFailed, find.Online.IsOffline));
        Assert.False(find.HasNoResults);
        provider.Failure = null;
        await find.Online.RetryAsync();
        _ = Assert.Single(find.Results);
        Assert.Equal((false, false), (find.Online.HasFailed, find.Online.IsOffline));
    }

    [Fact]
    public async Task AnAnswerWithoutAMatchSaysSo()
    {
        FindViewModel find = new(new FakeOpenLibrary { Works = [] }) { Query = "missing" };

        await find.SearchAsync();

        Assert.True(find.HasNoResults);
    }

    [Fact]
    public async Task LeavingTheSearchStopsItsRequestAndKeepsTheText()
    {
        FakeOpenLibrary provider = new() { Gate = new TaskCompletionSource() };
        Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert");
        LibraryViewModel library = StackScreen.Open(provider, book);
        library.FindOrAddCommand.Execute(parameter: null);
        FindViewModel find = library.Add.Find;
        find.Query = "Dune";
        Task searching = find.SearchAsync();

        library.OpenCommand.Execute(book.Id);
        await searching.ConfigureAwait(true);

        Assert.False(find.Online.IsBusy);
        Assert.True(library.GoBack());
        Assert.True(library.ShowFind);
        Assert.Equal(("Dune", true), (find.Query, find.CanSubmit));
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
        library.FindOrAddCommand.Execute(parameter: null);
        Assert.Equal("", find.Query);
    }

    [Fact]
    public async Task AFullRawPageWithOneInvalidRecordStillHasAnotherPage()
    {
        string works = string.Join(',', Enumerable.Range(1, FULL_RAW_PAGE - 1).Select(index =>
            string.Create(CultureInfo.InvariantCulture, $"{{\"key\":\"/works/OL{index}W\",\"title\":\"Dune\"}}")))
            + ",{\"title\":\"No identifier\"}";
        string editions = string.Join(',', Enumerable.Range(1, FULL_RAW_PAGE - 1).Select(index =>
            string.Create(CultureInfo.InvariantCulture, $"{{\"key\":\"/books/OL{index}M\",\"title\":\"Dune\"}}")))
            + ",{\"key\":\"/books/not-a-key\",\"title\":\"Bad\"}";
        using RoutingHandler handler = new(works, editions);
        using HttpClient http = new(handler);
        using OpenLibrary provider = new(http);
        FindViewModel find = new(provider) { Query = "Dune" };

        await find.SearchAsync();

        Assert.Equal(19, find.Results.Count);
        Assert.True(find.CanShowMore);
        EditionsViewModel list = new(provider, find.Results[0].Work, "", _ => { });
        await list.LoadAsync();
        Assert.Equal(19, list.Shown.Count);
        Assert.True(list.CanShowMore);
    }

    private sealed class RoutingHandler(string works, string editions) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            string json = path.Contains("/editions.json", StringComparison.Ordinal)
                ? "{\"entries\":[" + editions + "]}"
                : "{\"docs\":[" + works + "]}";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
        }
    }
}
