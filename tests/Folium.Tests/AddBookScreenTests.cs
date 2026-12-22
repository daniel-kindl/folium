using Avalonia.Controls;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.Search;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class AddBookScreenTests
{
    private const string RESULT = "Dune, Frank Herbert, 1965, English";
    private static readonly Book Emma = new(Guid.NewGuid(), "Emma", "Jane Austen");
    private static readonly SearchException Offline = new("Could not reach Open Library.") { IsOffline = true };

    [Fact]
    public async Task ABookFromAResultIsSavedWithTwoTaps()
    {
        FakeOpenLibrary provider = new();
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.Covers.Answer(keepCovers: false);
            Search(screen);

            screen.Press(RESULT);
            screen.Press("Add to library");

            Assert.Equal("Dune", Assert.Single(screen.Library.Books).Title);
            Assert.Contains("Dune is saved in your library.", screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, provider);
    }

    [Fact]
    public async Task OnlyTheSearchKeyAndTheSearchButtonAskOpenLibrary()
    {
        FakeOpenLibrary provider = new();
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Find or add");
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.True(screen.View.Named<TextBox>("FindInput").IsFocused);
            Assert.Null(screen.View.GetVisualDescendants().OfType<BottomBar>().SingleOrDefault(bar => bar.IsEffectivelyVisible));

            screen.Type("FindInput", "Emma");
            Assert.Empty(provider.Requests);
            Assert.Contains("In your library", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.PressEnter();
            Assert.False(screen.View.Named<TextBox>("FindInput").IsFocused);
            screen.Press("Clear");
            Assert.Equal("", screen.Library.Add.Find.Query);
            Assert.True(screen.View.Named<TextBox>("FindInput").IsFocused);
            screen.Type("FindInput", "Dune");
            Assert.Contains("Not in your library yet", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.Press("Search Open Library for “Dune”");

            Assert.Equal(["search Emma 1", "search Dune 1"], provider.Requests);
        }, scale: 1, provider, Emma);
    }

    [Fact]
    public async Task ASavedMatchOpensItsBookAndBackReturnsToTheSearch()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Find or add");
            screen.Type("FindInput", "Austen");

            screen.Press(Assert.Single(screen.Library.Add.Find.Saved).AccessibleName);

            Assert.True(screen.Library.ShowDetails);
            Assert.True(screen.Library.GoBack());
            screen.Update();
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.Equal("Austen", screen.View.Named<TextBox>("FindInput").Text);
            Assert.False(screen.View.Named<TextBox>("FindInput").IsFocused);
            screen.Press("To read");
            screen.Choose("Reading");
            Assert.Equal(ReadingStatus.Reading, Assert.Single(screen.Library.Books).Status);
            screen.Press("Back");
            Assert.True(screen.Library.ShowLibrary);
        }, scale: 1, Emma);
    }

    [Fact]
    public async Task AFailedChangeShowsItsErrorInTheSearch()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Find or add");

            // A failed status change sets the same message as this public call.
            screen.Library.ShowBackupError("Folium could not save this change.");
            screen.Update();

            Assert.Contains("Folium could not save this change.", screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, Emma);
    }

    [Fact]
    public async Task ThePersonChoosesTheEditionTheStatusAndTheShelf()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Search(screen);
            screen.Press(RESULT);

            screen.Press("Edition, English, 1990, Ace");
            screen.Press("Czech");
            screen.Press("Duna, Czech, 2006, Baronet, Page count unknown");
            screen.Type("AddPagesInput", "523");
            screen.Press("Finished");
            screen.Press("Favourites");
            screen.Press("Add to library");
            screen.Press("Finish book");

            Book saved = Assert.Single(screen.Library.Books);
            Assert.Equal(("Duna", 523, ReadingStatus.Finished, "2026-12-22"), (saved.Title, saved.PageCount, saved.Status, saved.FinishedOn?.ToString()));
            Assert.Equal([StackScreen.ShelfId], saved.ShelfIds);
        }, scale: 1, new FakeOpenLibrary());
    }

    [Fact]
    public async Task ABookIsAddedByHandFromAFailedSearch()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Search(screen);
            Assert.Contains("You are offline. Your library still works.", screen.View.VisibleText(), StringComparer.Ordinal);
            _ = screen.View.VisibleButton("Try again");

            screen.Press("Add by hand");
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Assert.True(screen.View.Named<TextBox>("AddTitleInput").IsFocused);
            screen.Press("Add to library");
            Assert.Contains("Enter a title and an author.", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.Type("AddTitleInput", "Dune");
            screen.Type("AddAuthorInput", "Frank Herbert");
            screen.Press("Add to library");

            Assert.Equal("Dune", Assert.Single(screen.Library.Books).Title);
        }, scale: 1, new FakeOpenLibrary { Failure = Offline });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task EveryStepFitsTheScreen(double scale)
    {
        FakeOpenLibrary provider = new() { HasAnotherPage = true };
        await StackScreen.ShowAsync(screen =>
        {
            LibraryViewModel library = screen.Library;
            FindViewModel find = library.Add.Find;
            Action[] steps =
            [
                () => library.FindOrAddCommand.Execute(parameter: null),
                () => find.Query = "a",
                () => find.SearchCommand.Execute(parameter: null),
                () => provider.Failure = Offline,
                () => find.ShowMoreCommand.Execute(parameter: null),
                () => provider.Failure = new SearchException("Open Library did not answer."),
                () => library.Add.AddResultCommand.Execute(find.Results[0]),
                () => provider.Failure = null,
                () => library.Add.Book!.RetryCommand.Execute(parameter: null),
                () => library.Add.Book!.SaveCommand.Execute(parameter: null),
                () => library.GoBack(),
                () => library.Add.Book!.ChooseEditionCommand.Execute(parameter: null),
                () => library.GoBack(),
                () => library.Add.Book!.EditDetailsCommand.Execute(parameter: null),
                () => library.Add.Book!.PagesText = "x",
                () => library.Add.Book!.SaveCommand.Execute(parameter: null),
                () => library.Add.Book!.AddByHandCommand.Execute(parameter: null),
            ];
            Assert.All(steps, step =>
            {
                step();
                screen.Update();
                screen.AssertFits();
            });
        }, scale, provider, Emma);
    }

    private static void Search(StackScreen screen)
    {
        screen.Press("Find or add");
        screen.Type("FindInput", "Dune");
        screen.PressEnter();
    }
}
