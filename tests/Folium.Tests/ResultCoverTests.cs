using System.Globalization;
using Avalonia.Controls;
using Avalonia.Threading;
using Folium.Search;
using Folium.ViewModels;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class ResultCoverTests
{
    private const int LAST = 20;

    [Fact]
    public async Task ACoverLoadsOnceAndOnlyOnTheScreen()
    {
        FakeOpenLibrary provider = new();
        OnlineCover cover = (await StackScreen.Open(provider).FindResultAsync().ConfigureAwait(true)).Cover!;
        Assert.Empty(provider.Covers);

        cover.IsOnScreen = true;
        cover.IsOnScreen = false;
        cover.IsOnScreen = true;

        Assert.Equal([42], provider.Covers);
        Assert.Equal([1, 2, 3], cover.Bytes.ToArray());
    }

    [Fact]
    public async Task ACoverThatLeavesTheScreenStopsWaiting()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        OnlineCover cover = (await StackScreen.Open(provider).FindResultAsync().ConfigureAwait(true)).Cover!;
        cover.IsOnScreen = true;

        cover.IsOnScreen = false;

        Assert.Equal([42], provider.CanceledCovers);
    }

    [Fact]
    public async Task AFailedCoverStaysEmptyWithoutAnError()
    {
        FakeOpenLibrary provider = new() { CoverFailure = new SearchException("Open Library did not answer.") };
        LibraryViewModel library = StackScreen.Open(provider);
        OnlineCover cover = (await library.FindResultAsync().ConfigureAwait(true)).Cover!;

        cover.IsOnScreen = true;

        Assert.Equal([42], provider.Covers);
        Assert.True(cover.Bytes.IsEmpty);
        Assert.False(library.Add.Find.Online.HasFailed);
        Assert.Null(library.SaveError);
    }

    [Fact]
    public async Task LeavingTheSearchCancelsCoversAndBackLoadsThemAgain()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        LibraryViewModel library = StackScreen.Open(provider);
        OnlineCover cover = (await library.FindResultAsync().ConfigureAwait(true)).Cover!;
        cover.IsOnScreen = true;

        library.Add.AddByHandCommand.Execute(parameter: null);
        Assert.Equal([42], provider.CanceledCovers);
        cover.IsOnScreen = false;
        cover.IsOnScreen = true;
        Assert.Equal([42], provider.Covers);

        Assert.True(library.GoBack());
        Assert.Equal([42, 42], provider.Covers);
    }

    [Fact]
    public async Task ANewQueryCancelsTheCoversOfTheOldResults()
    {
        FakeOpenLibrary provider = new() { CoverGate = new TaskCompletionSource() };
        LibraryViewModel library = StackScreen.Open(provider);
        (await library.FindResultAsync().ConfigureAwait(true)).Cover!.IsOnScreen = true;

        library.Add.Find.Query = "Emma";

        Assert.Equal([42], provider.CanceledCovers);
    }

    [Fact]
    public async Task OnlyTheVisibleResultsLoadTheirCovers()
    {
        FakeOpenLibrary provider = ManyResults();
        await StackScreen.ShowAsync(screen =>
        {
            Search(screen);
            Assert.Contains(1, provider.Covers);
            Assert.DoesNotContain(LAST, provider.Covers);

            screen.View.Named<ScrollViewer>("FindScroll").ScrollToEnd();
            screen.Update();

            Dispatcher.UIThread.RunJobs();
            Assert.Contains(LAST, provider.Covers);
            Assert.Contains(1, provider.CanceledCovers);
            Assert.DoesNotContain(LAST, provider.CanceledCovers);
        }, scale: 1, provider);
    }

    [Fact]
    public async Task OnlyTheVisibleEditionsLoadTheirCovers()
    {
        FakeOpenLibrary provider = ManyResults();
        provider.Works = [provider.Works[0] with { Suggested = null }];
        provider.Editions = [.. Enumerable.Range(1, LAST).Select(Edition)];
        await StackScreen.ShowAsync(screen =>
        {
            Search(screen);
            screen.Press("Dune, Frank Herbert, 1965");
            Assert.Contains(1, provider.Covers);
            Assert.DoesNotContain(LAST, provider.Covers);

            Assert.True(screen.Library.GoBack());
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(provider.Covers, provider.CanceledCovers);
        }, scale: 1, provider);
    }

    private static FakeOpenLibrary ManyResults()
    {
        return new FakeOpenLibrary
        {
            CoverGate = new TaskCompletionSource(),
            Works = [.. Enumerable.Range(1, LAST).Select(id => new SearchWork(string.Create(CultureInfo.InvariantCulture, $"/works/OL{id}W"), "Dune", "Frank Herbert", "1965", Suggested: Edition(id)))],
        };
    }

    private static SearchEdition Edition(int id)
    {
        return FakeOpenLibrary.English with { Key = string.Create(CultureInfo.InvariantCulture, $"/books/OL{id}M"), CoverId = id };
    }

    private static void Search(StackScreen screen)
    {
        screen.Press("Find or add");
        screen.Type("FindInput", "Dune");
        screen.PressEnter();
        screen.Update();
    }
}
