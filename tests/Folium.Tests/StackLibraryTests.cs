using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class StackLibraryTests
{
    private const string LONG_SHELF = "Books about the sea and everything in it";
    private static readonly string[] MarkedTabs = ["Library", "Stats"];
    private static readonly string[] Tabs = ["Library", "Find or add", "Stats"];
    private static readonly Book Dune = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 600, Progress = 150 };
    private static readonly Book Emma = new(Guid.NewGuid(), "Emma", "Jane Austen", ReadingStatus.Finished) { PageCount = 450 };
    private static readonly Book Ulysses = new(Guid.NewGuid(), "Ulysses", "James Joyce", metadata: null, shelfIds: [StackScreen.ShelfId]);

    [Fact]
    public async Task BooksBeingReadComeFirstAndEachSpineSpeaksItsStatus()
    {
        await StackScreen.ShowAsync(screen =>
        {
            ItemsControl reading = screen.View.Named<ItemsControl>("LibraryReadingList");
            ItemsControl others = screen.View.Named<ItemsControl>("LibraryBooksList");

            Assert.True(screen.BoundsOf(reading).Bottom <= screen.BoundsOf(others).Top);
            Assert.Equal(["Dune, Frank Herbert, Reading, 25%, page 150 of 600"], Spines(reading), StringComparer.Ordinal);
            Assert.Equal(["Emma, Jane Austen, Finished", "Ulysses, James Joyce, To read"], Spines(others), StringComparer.Ordinal);
            Assert.Contains("25%", reading.VisibleText(), StringComparer.Ordinal);
            Assert.Contains("page 150", reading.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, Dune, Emma, Ulysses);
    }

    [Fact]
    public async Task ThePageIsUpdatedFromTheLibrary()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Update page");
            screen.View.Named<TextBox>("PageInput").Text = "300";
            screen.Press("Save page");

            Assert.True(screen.Library.ShowLibrary);
            Assert.Contains("50%", screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, Dune, Emma);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task ASecondBookThatIsBeingReadFitsBelowTheFirst(double scale)
    {
        Book second = new(Guid.NewGuid(), "The Unbearable Lightness of Being", "Milan Kundera", ReadingStatus.Reading) { Progress = 12 };

        await StackScreen.ShowAsync(screen =>
        {
            ItemsControl first = screen.View.Named<ItemsControl>("LibraryReadingList");
            ItemsControl others = screen.View.Named<ItemsControl>("LibraryAlsoReadingList");

            Assert.True(screen.BoundsOf(first).Bottom <= screen.BoundsOf(others).Top);
            Assert.Equal(["The Unbearable Lightness of Being, Milan Kundera, Reading, 12%"], Spines(others), StringComparer.Ordinal);
            screen.AssertFits();
        }, scale, Dune, second);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task EveryControlOnTheLibraryCanBeTouched(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            Button[] buttons = [.. screen.View.GetVisualDescendants().OfType<Button>().Where(button => button is not RepeatButton && button.IsEffectivelyVisible)];

            Assert.NotEmpty(buttons);
            Assert.All(buttons, button => Assert.True(button.Bounds is { Width: >= 48, Height: >= 48 }, $"{button.Name} {button.Bounds}"));
            Assert.All(buttons, button => Assert.True(screen.BoundsOf(button).Right <= 360, $"{button.Name} {screen.BoundsOf(button)}"));
            Assert.All(Tabs, name => Assert.NotNull(screen.View.VisibleButton(name)));
        }, scale, Dune, Emma, Ulysses);
    }

    [Theory]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task LargeTextGivesEachSpineTheFullWidthAndTheWholeTitle(double scale)
    {
        Book longTitle = new(Guid.NewGuid(), "The Unbearable Lightness of Being", "Milan Kundera") { PageCount = 100 };

        await StackScreen.ShowAsync(screen =>
        {
            Assert.All(screen.View.GetVisualDescendants().OfType<BookSpine>().Where(spine => spine.IsEffectivelyVisible),
                spine => Assert.Equal(328, spine.Bounds.Width, tolerance: 0.5));
            TextBlock title = screen.View.Named<ItemsControl>("LibraryBooksList").GetVisualDescendants().OfType<TextBlock>().Single();
            Assert.True(title.TextLayout.TextLines.Count > 1);
            Assert.DoesNotContain(title.TextLayout.TextLines, line => line.HasCollapsed);
            Assert.Contains("25%", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.Contains("page 150", screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale, Dune, longTitle);
    }

    [Fact]
    public async Task OneSheetCombinesStatusShelfAndSortAndCountsTheResult()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Assert.Equal("Title A–Z", screen.Library.FilterControlLabel);
            screen.Press("Title A–Z");
            _ = screen.View.VisibleButton("Show 3 books");

            screen.Library.SortCommand.Execute("author-desc");
            screen.Library.FilterCommand.Execute("to-read");
            screen.Press("Favourites");

            Assert.Equal("To read, Favourites", screen.Library.FilterControlLabel);
            screen.Press("Show 1 book");

            Assert.False(screen.Library.ShowFilterSheet);
            Assert.Equal(["Ulysses, James Joyce, To read"], Spines(screen.View.Named<ItemsControl>("LibraryBooksList")), StringComparer.Ordinal);
        }, scale: 1, Dune, Emma, Ulysses);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task ALongShelfNameIsNeverCut(double scale)
    {
        Book book = new(Guid.NewGuid(), "Dune", "An author with a name that needs much more than one line", ReadingStatus.Reading);

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShelfState!.ShelfNameInput = LONG_SHELF;
            screen.Library.ShelfState.CreateShelfCommand.Execute(parameter: null);
            screen.Press("Title A–Z");
            Assert.Empty(screen.View.CrowdedButtons());
            screen.Press(LONG_SHELF);
            screen.Library.FilterCommand.Execute("reading");
            screen.Update();
            Assert.Empty(screen.OutsideTheScreen());
            Assert.Empty(screen.View.CutText());

            screen.Library.ToggleFilterSheetCommand.Execute(parameter: null);
            screen.Update();

            Assert.Contains($"Reading, {LONG_SHELF}", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.Empty(screen.OutsideTheScreen());
            Assert.Empty(screen.View.CutText());
            Assert.Empty(screen.View.CrowdedButtons());
            screen.Library.ClearFiltersCommand.Execute(parameter: null);
            screen.Update();
            Assert.Empty(screen.View.CutText());
        }, scale, book);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task EveryNewScreenAndMessageFitsTheScreen(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            LibraryViewModel library = screen.Library;
            library.AddByHand("Emma", "Jane Austen");
            library.ChangeStatus(Dune.Id, ReadingStatus.ToRead);
            screen.Update();
            Assert.True(library.ShowSnackbar && library.Reading!.HasUndo);
            _ = screen.View.VisibleButton("Undo");
            screen.AssertFits();

            library.ChangeStatus(Dune.Id, ReadingStatus.Reading);
            Action[] steps =
            [
                () => library.ShowStatsCommand.Execute(parameter: null), () => library.OpenCommand.Execute(Dune.Id),
                () => library.Reading.OpenPage(Dune.Id), () => library.Reading.OpenLength(Dune.Id), () => library.Reading.EditStart(Dune.Id),
                () => library.Reading.Date!.Choose(DateChoice.Day), () => library.Reading.Date!.Choose(DateChoice.Year),
            ];
            Assert.All(steps, step =>
            {
                step();
                screen.Update();
                screen.AssertFits();
            });
        }, scale, Dune);
    }

    [Fact]
    public async Task AFilterWithoutMatchesOffersToClearIt()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.FilterCommand.Execute("finished");
            screen.Library.ShelfState!.SelectFilterCommand.Execute(StackScreen.ShelfId);
            screen.Update();
            Assert.True(screen.Library.ShowNoMatches);

            screen.Press("Clear filters");

            Assert.Null(screen.Library.FilterLabel);
            Assert.Equal(3, screen.Library.ShownBooks.Count);
        }, scale: 1, Dune, Emma, Ulysses);
    }

    [Fact]
    public async Task ABookInTheListBelowTheCardChangesItsStatus()
    {
        Book second = new(Guid.NewGuid(), "Ulysses", "James Joyce", ReadingStatus.Reading) { Progress = 12 };

        await StackScreen.ShowAsync(screen =>
        {
            screen.PressIn(screen.View.Named<ItemsControl>("LibraryAlsoReadingList"), "Reading");
            screen.Choose("To read");

            Assert.Equal(["Ulysses, James Joyce, To read"], Spines(screen.View.Named<ItemsControl>("LibraryBooksList")), StringComparer.Ordinal);
        }, scale: 1, Dune, second);
    }

    [Fact]
    public async Task TheFilledButtonOfTheCardCounts()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Assert.Empty(screen.View.ExtraFilledButtons());

            Button extra = new() { Content = "Extra", Classes = { "folium-primary" } };
            screen.View.Content = new StackPanel { Children = { extra, new Button { Content = "Card", Classes = { "folium-on-spine" } } } };
            screen.Update();

            Assert.Equal(["Card"], screen.View.ExtraFilledButtons(), StringComparer.Ordinal);
        }, scale: 1, Dune);
    }

    [Fact]
    public async Task TheKeyboardFocusShowsOnTheButtonOfTheCard()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Button update = screen.View.Named<ItemsControl>("LibraryReadingList").GetVisualDescendants().OfType<Button>().Single(button => button.Classes.Contains("folium-on-spine"));

            Assert.True(update.Focus(NavigationMethod.Tab));
            screen.Update();

            Assert.Equal(update.Foreground, update.BorderBrush);
        }, scale: 1, Dune);
    }

    [Fact]
    public async Task ANormalSpineChangesItsStatusAndOffersUndo()
    {
        Book finished = Emma with { FinishedOn = ReadingDate.ForYear(2026) };

        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Finished");
            screen.Choose("To read");
            Assert.Equal(["Emma, Jane Austen, To read"], Spines(screen.View.Named<ItemsControl>("LibraryBooksList")), StringComparer.Ordinal);

            screen.Press("Undo");

            Assert.Equal(finished, Assert.Single(screen.Library.Books));
        }, scale: 1, finished);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheEmptyLibraryFitsTheScreen(double scale)
    {
        await StackScreen.ShowAsync(screen => screen.AssertFits(), scale);
    }

    [Fact]
    public async Task FinishingFromASpineAsksForTheDateAndOffersUndo()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Reading");
            screen.Choose("Finished");
            screen.Press("Only the year");
            Assert.True(screen.View.Named<TextBox>("YearInput").IsEffectivelyVisible);
            screen.Press("Finish book");

            Assert.Empty(screen.Library.Sections.Reading);
            Assert.Contains("Dune is now Finished.", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Undo");

            BookRow row = Assert.Single(screen.Library.Sections.Reading);
            Assert.Equal((150, false), (row.Page, screen.Library.Reading!.HasUndo));
        }, scale: 1, Dune, Emma);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheOpenTabHasAMarkerAndNotOnlyAColour(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            Assert.Equal([true, false], TabMarkers(screen));

            screen.Press("Stats");

            Assert.Equal([false, true], TabMarkers(screen));
        }, scale, Dune);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheThreeTabsHaveTheSameWidth(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            double[] widths = [.. Tabs.Select(tab => screen.View.VisibleButton(tab).Bounds.Width)];

            Assert.All(widths, width => Assert.Equal(widths[0], width, tolerance: 1));
            Assert.True(widths.Sum() > 0.9 * screen.View.Bounds.Width);
            Assert.All(
                Tabs.Zip(Tabs.Skip(1), (left, right) => screen.View.VisibleButton(right).Bounds.X - screen.View.VisibleButton(left).Bounds.Right),
                gap => Assert.Equal(8, gap, tolerance: 1));
            screen.AssertFits();
        }, scale, Dune);
    }

    [Fact]
    public async Task TheIconsOfTheOtherReadingBooksHaveTheTextColor()
    {
        Book second = Dune with { Id = Guid.NewGuid(), Title = "Kindred" };

        await StackScreen.ShowAsync(screen =>
        {
            Avalonia.Controls.Shapes.Path[] icons = [.. screen.View.Named<ItemsControl>("LibraryAlsoReadingList").GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>()];

            Assert.NotEmpty(icons);
            Assert.All(icons, icon => Assert.Equal(screen.View.Foreground, icon.Stroke));
        }, scale: 1, Dune, second);
    }

    [Fact]
    public async Task FindOrAddOpensFromTheStatsTab()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Stats");
            Assert.Contains("2026", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Find or add");

            Assert.True(screen.Library.ShowFind);
            Assert.True(screen.Library.GoBack());
            Assert.True(screen.Library.ShowLibrary);
        }, scale: 1, Dune);
    }

    private static bool[] TabMarkers(StackScreen screen)
    {
        return [.. MarkedTabs.Select(tab => screen.View.VisibleButton(tab).GetVisualDescendants().OfType<Border>()
            .Any(border => border.Classes.Contains("folium-tab-marker") && border is { IsEffectivelyVisible: true, Opacity: 1, Bounds: { Width: > 0, Height: > 0 } }))];
    }

    private static string?[] Spines(ItemsControl list)
    {
        return [.. list.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("folium-spine")).Select(Avalonia.Automation.AutomationProperties.GetName)];
    }
}
