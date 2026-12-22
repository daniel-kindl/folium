using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class LibraryCoverTests
{
    private static readonly Guid BookId = new(0xaaaaaaaa, 0xbbbb, 0xcccc, 0xdd, 0xdd, 0xee, 0xee, 0xee, 0xee, 0xee, 0xee);

    [Fact]
    public async Task DetailsWithoutACoverShowNoCover()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            BookMetadata metadata = new(
                "/works/OL1W",
                "/books/OL2M",
                "Simon & Schuster",
                "2025",
                "9781668032145",
                "",
                "eng",
                "",
                CoverId: null,
                Cover: ReadOnlyMemory<byte>.Empty);
            Book book = new(BookId, "Protocols", "Andrew Huberman", ReadingStatus.Reading, metadata);
            LibraryViewModel library = LibraryViewModel.Open(new MutableStore([book]));
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 400, Height = 850, RequestedThemeVariant = ThemeVariant.Dark };
            window.Show();
            library.OpenCommand.Execute(book.Id);
            window.UpdateLayout();

            LocalCover savedCover = view.Named<LocalCover>("SavedCover");
            Assert.False(savedCover.IsEffectivelyVisible);
            Assert.DoesNotContain(view.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text?.EndsWith("aved cover", StringComparison.Ordinal) == true);
            Assert.DoesNotContain(view.GetVisualDescendants().OfType<TextBlock>(), text =>
                string.Equals(text.Text, "Edition", StringComparison.Ordinal) && text.IsEffectivelyVisible);
            library.EditCommand.Execute(parameter: null);
            window.UpdateLayout();
            CheckBox keepCover = view.FindControl<CheckBox>("KeepCoverInput")!;
            Assert.False(keepCover.IsEffectivelyVisible);
            Assert.DoesNotContain(view.GetVisualDescendants().OfType<TextBlock>(), text =>
                string.Equals(text.Text, "Cover images can have separate copyright restrictions. Leave the box unchecked to save without a cover.", StringComparison.Ordinal)
                && text.IsEffectivelyVisible);
            TextBox description = view.FindControl<TextBox>("DescriptionInput")!;
            Assert.Equal(TextWrapping.Wrap, description.TextWrapping);
            Assert.True(description.AcceptsReturn);
            Assert.True(description.MaxHeight <= 160);
            TextBox edition = view.FindControl<TextBox>("EditionInput")!;
            Assert.True(edition.Focus());
            window.UpdateLayout();
            Border field = edition.GetVisualDescendants().OfType<Border>().Single(border => string.Equals(border.Name, "PART_BorderElement", StringComparison.Ordinal));
            AssertBrushColor("#1B212B", field.Background);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task UnavailableDecodedCoverShowsFallbackAndKeepsBookDetails()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            BookMetadata metadata = new("/works/OL1W", "/books/OL2M", "", "", "", "", "", "", 42, new byte[] { 1, 2, 3 });
            LibraryViewModel library = LibraryViewModel.Open(new MutableStore([new Book(Guid.NewGuid(), "Dune", "Frank Herbert", metadata: metadata)]));
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 400, Height = 850 };
            window.Show();
            library.OpenCommand.Execute(Assert.Single(library.Books).Id);
            window.UpdateLayout();
            // The headless decoder accepts all bytes. Reproduce the failed decoder result.
            view.Named<LocalCover>("SavedCover").Source = null;
            Assert.Contains(view.GetVisualDescendants().OfType<TextBlock>(), text => string.Equals(text.Text, "No saved cover", StringComparison.Ordinal) && text.IsEffectivelyVisible);
            Assert.True(library.ShowDetails);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    private static void AssertBrushColor(string expected, IBrush? actual)
    {
        SolidColorBrush brush = Assert.IsType<SolidColorBrush>(actual);
        Assert.Equal(Color.Parse(expected), brush.Color);
    }

    private sealed class MutableStore(IReadOnlyList<Book> initialBooks) : IBookStore
    {
        private IReadOnlyList<Book> _books = initialBooks;

        public LibrarySnapshot Read()
        {
            return new(_books, []);
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _books = [.. snapshot.Books];
        }
    }
}
