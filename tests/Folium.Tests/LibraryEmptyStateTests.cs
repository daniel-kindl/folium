using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class LibraryEmptyStateTests
{
    [Fact]
    public async Task EmptyLibraryAndFilterWithNoResultsShowDifferentMessages()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            LibraryViewModel emptyLibrary = LibraryViewModel.Open(new SnapshotStore([]));
            MainView emptyView = new() { DataContext = emptyLibrary };
            Window emptyWindow = new() { Content = emptyView, Width = 400, Height = 850 };
            emptyWindow.Show();
            emptyWindow.UpdateLayout();

            TextBlock emptyMessage = emptyView.GetVisualDescendants().OfType<TextBlock>()
                .Single(text => string.Equals(text.Text, "Start your stack", StringComparison.Ordinal));
            Assert.True(emptyMessage.IsVisible);

            Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert");
            LibraryViewModel noMatchesLibrary = LibraryViewModel.Open(new SnapshotStore([book]));
            noMatchesLibrary.FilterCommand.Execute("finished");
            MainView noMatchesView = new() { DataContext = noMatchesLibrary };
            Window noMatchesWindow = new() { Content = noMatchesView, Width = 400, Height = 850 };
            noMatchesWindow.Show();
            noMatchesWindow.UpdateLayout();

            TextBlock noMatchesMessage = noMatchesView.GetVisualDescendants().OfType<TextBlock>()
                .Single(text => string.Equals(text.Text, "No books with this status.", StringComparison.Ordinal));
            Assert.True(noMatchesMessage.IsVisible);
            emptyWindow.Close();
            noMatchesWindow.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task FilterAndSortControlsWorkAtPhoneWidth()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            AssertEmptyLibraryHidesTheControls();
            AssertSortAtPhoneWidth();
        }, TestContext.Current.CancellationToken);
    }

    private static void AssertEmptyLibraryHidesTheControls()
    {
        LibraryViewModel emptyLibrary = LibraryViewModel.Open(new SnapshotStore([]));
        MainView emptyView = new() { DataContext = emptyLibrary };
        Window emptyWindow = new() { Content = emptyView, Width = 360, Height = 640 };
        emptyWindow.Show();
        emptyWindow.UpdateLayout();

        Assert.False(emptyView.Named<Button>("FilterControl").IsEffectivelyVisible);
        emptyWindow.Close();
    }

    private static void AssertSortAtPhoneWidth()
    {
        Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert");
        LibraryViewModel library = LibraryViewModel.Open(new SnapshotStore([book]));
        MainView view = new() { DataContext = library };
        Window window = new() { Content = view, Width = 360, Height = 640 };
        window.Show();
        window.UpdateLayout();

        library.ToggleFilterSheetCommand.Execute(parameter: null);
        window.UpdateLayout();
        WrapPanel sortGrid = view.Named<WrapPanel>("SortGrid");
        Button titleAscending = view.Named<Button>("TitleAscendingSort");
        Button authorDescending = view.Named<Button>("AuthorDescendingSort");
        Assert.True(view.Named<ScrollViewer>("LibraryContentScroll").IsEffectivelyVisible);
        Assert.Contains("folium-primary", titleAscending.Classes, StringComparer.Ordinal);

        library.FilterCommand.Execute("finished");
        window.UpdateLayout();
        TextBlock noMatch = view.GetVisualDescendants().OfType<TextBlock>()
            .Single(text => string.Equals(text.Text, "No books with this status.", StringComparison.Ordinal));
        Assert.True(noMatch.IsVisible);
        Assert.Equal(4, sortGrid.Children.OfType<Button>().Count());

        authorDescending.Command!.Execute(authorDescending.CommandParameter);
        window.UpdateLayout();
        Assert.Equal("Author Z–A", library.SortLabel);
        Assert.Contains("folium-primary", authorDescending.Classes, StringComparer.Ordinal);
        Assert.DoesNotContain("folium-primary", titleAscending.Classes, StringComparer.Ordinal);
        library.ClearFiltersCommand.Execute(parameter: null);
        window.UpdateLayout();
        Assert.False(noMatch.IsEffectivelyVisible);
        window.Close();
    }

    private sealed class SnapshotStore(IReadOnlyList<Book> initialBooks) : IBookStore
    {
        public LibrarySnapshot Read()
        {
            return new(initialBooks, []);
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            throw new InvalidOperationException("The library empty state test must not save books.");
        }
    }
}
