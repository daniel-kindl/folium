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
public sealed class OpenLeafReviewTests
{
    private static readonly Guid BookId = new(0x11111111, 0x2222, 0x3333, 0x44, 0x44, 0x55, 0x55, 0x55, 0x55, 0x55, 0x55);

    [Fact]
    public async Task SelectedFilterShowsACheckInTheOnPrimaryColor()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            LibraryViewModel library = LibraryViewModel.Open(new MemoryStore([new Book(BookId, "Middlemarch", "George Eliot")]));
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 412, Height = 915, RequestedThemeVariant = ThemeVariant.Light };
            window.Show();
            library.ToggleFilterSheetCommand.Execute(parameter: null);
            window.UpdateLayout();

            Viewbox allCheck = Check(view, "AllFilter");
            Assert.True(allCheck.IsEffectivelyVisible);
            AssertColor("#FFFFFF", Mark(allCheck).Stroke);
            Assert.False(Check(view, "ToReadFilter").IsEffectivelyVisible);

            window.RequestedThemeVariant = ThemeVariant.Dark;
            window.UpdateLayout();
            AssertColor("#11151C", Mark(allCheck).Stroke);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    private static Viewbox Check(MainView view, string filter)
    {
        return view.Named<Button>(filter).GetVisualDescendants().OfType<Viewbox>()
            .Single(box => box.Classes.Contains("folium-check"));
    }

    private static Avalonia.Controls.Shapes.Path Mark(Viewbox check)
    {
        return Assert.IsType<Avalonia.Controls.Shapes.Path>(check.Child);
    }

    private static void AssertColor(string expected, IBrush? actual)
    {
        SolidColorBrush brush = Assert.IsType<SolidColorBrush>(actual);
        Assert.Equal(Color.Parse(expected), brush.Color);
    }

    private sealed class MemoryStore(IReadOnlyList<Book> books) : IBookStore
    {
        private IReadOnlyList<Book> _books = books;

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
