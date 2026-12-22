using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class LibraryViewTests
{
    private static readonly (int Width, int Height)[] LayoutSizes = [(400, 850), (850, 400)];
    private static readonly (int Width, int Height)[] PortraitLayoutSize = [(400, 850)];
    private static readonly double[] FontScales = [1, 1.5, 2];

    [Fact]
    public async Task PrimaryActionIconUsesOnPrimaryInBothThemes()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            MainView view = new() { DataContext = LibraryViewModel.Open(new EmptyStore()) };
            Window window = new()
            {
                Content = view,
                RequestedThemeVariant = ThemeVariant.Light,
                Width = 400,
                Height = 850,
            };
            window.Show();
            window.UpdateLayout();

            Avalonia.Controls.Shapes.Path[] icons = [.. view.GetVisualDescendants()
                .OfType<Avalonia.Controls.Shapes.Path>()
                .Where(path => path.Classes.Contains("folium-icon-primary"))];
            Assert.NotEmpty(icons);
            Assert.All(icons, icon => AssertBrushColor("#FFFFFF", icon.Stroke));

            window.RequestedThemeVariant = ThemeVariant.Dark;
            window.UpdateLayout();
            Assert.All(icons, icon => AssertBrushColor("#11151C", icon.Stroke));
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task TheControlNamesTheActiveFilter()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            LibraryViewModel library = LibraryViewModel.Open(new OneBookStore());
            library.FilterCommand.Execute("reading");
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 400, Height = 850 };
            window.Show();
            window.UpdateLayout();

            Button control = view.Named<Button>("FilterControl");
            Assert.Equal("Reading", AutomationProperties.GetName(control));
            Assert.Contains("Reading", control.VisibleText(), StringComparer.Ordinal);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task LibraryActionsKeepTheirTouchBoundsInPortraitAndLandscape()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            App app = Assert.IsType<App>(Application.Current);
            foreach (double scale in FontScales)
            {
                app.ApplySystemFontScale(scale);
                (int Width, int Height)[] sizes = scale == 1 ? LayoutSizes : PortraitLayoutSize;
                foreach ((int width, int height) in sizes)
                {
                    AssertLibraryLayout(width, height, scale);
                }
            }

            app.ApplySystemFontScale(1);
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task UnavailableDocumentPickerKeepsTheLibrary()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            LibraryViewModel library = LibraryViewModel.Open(new EmptyStore());
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 400, Height = 850 };
            window.Show();
            window.UpdateLayout();

            Button export = view.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Export backup"));
            export.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("Folium could not open the document picker.", library.SaveError);
            Assert.True(library.ShowLibrary);
            Assert.False(library.ShowRestore);

            Button restore = view.GetVisualDescendants().OfType<Button>().Single(button => Equals(button.Content, "Restore a backup") && button.IsEffectivelyVisible);
            restore.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Assert.Equal("Folium could not open the document picker.", library.SaveError);
            Assert.False(library.ShowRestore);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task SearchContentAlignsWithTheScreenTitle()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            LibraryViewModel library = LibraryViewModel.Open(new EmptyStore());
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 400, Height = 850 };
            window.Show();
            library.ShowSearchCommand.Execute(parameter: null);
            window.UpdateLayout();

            TextBlock title = view.GetVisualDescendants().OfType<TextBlock>().Single(text =>
                text.Classes.Contains("folium-title") && Equals(text.Text, "Find online"));
            TextBox query = view.GetVisualDescendants().OfType<TextBox>().Single(box => box.IsEffectivelyVisible);
            Button search = view.GetVisualDescendants().OfType<Button>().Single(button =>
                Equals(button.Content, "Search Open Library") && button.IsEffectivelyVisible);
            Assert.DoesNotContain(view.GetVisualDescendants().OfType<Button>(), button =>
                Equals(button.Content, "Back") && button.IsEffectivelyVisible);
            Assert.Equal(16, BoundsIn(view, title).Left, tolerance: 0.001);
            Assert.Equal(16, BoundsIn(view, query).Left, tolerance: 0.001);
            Assert.Equal(16, BoundsIn(view, search).Left, tolerance: 0.001);
            Assert.Equal(view.Bounds.Width - 16, BoundsIn(view, query).Right, tolerance: 0.001);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    private static void AssertLibraryLayout(int width, int height, double scale)
    {
        LibraryViewModel library = LibraryViewModel.Open(new EmptyStore());
        MainView view = new() { DataContext = library };
        Window window = new() { Content = view, Width = width, Height = height };
        window.Show();
        window.UpdateLayout();

        Button search = view.VisibleButton("Find a book");
        Button add = view.VisibleButton("Add by hand");
        _ = view.VisibleButton("Restore a backup");
        TextBlock emptyMessage = view.GetVisualDescendants().OfType<TextBlock>().Single(text => Equals(text.Text, "Start your stack"));

        Assert.True(emptyMessage.IsEffectivelyVisible);
        Assert.True(search.Bounds.Height >= 48);
        Assert.True(add.Bounds.Height >= 48);
        Rect emptyBounds = BoundsIn(view, emptyMessage);
        Rect addBounds = BoundsIn(view, add);
        Assert.False(view.Named<TextBox>("LibrarySearchInput").IsEffectivelyVisible);
        Assert.True(emptyBounds.Bottom <= addBounds.Top || addBounds.Bottom <= emptyBounds.Top,
            string.Create(CultureInfo.InvariantCulture, $"Empty bounds {emptyBounds}; add bounds {addBounds}; size {width}x{height}; scale {scale}."));

        Assert.False(view.Named<Button>("FilterControl").IsEffectivelyVisible);

        Assert.All(view.GetVisualDescendants().OfType<Button>()
                .Where(button => button is not RepeatButton && button.IsEffectivelyVisible),
            button => Assert.True(button.Bounds.Height >= 48));
        window.Width = width + 1;
        window.UpdateLayout();
        window.Width = width;
        window.UpdateLayout();
        window.Close();

        AssertFilterLayoutWithABook(width, height, scale);
    }

    private static void AssertFilterLayoutWithABook(int width, int height, double scale)
    {
        LibraryViewModel library = LibraryViewModel.Open(new OneBookStore());
        MainView view = new() { DataContext = library };
        Window window = new() { Content = view, Width = width, Height = height };
        window.Show();
        library.ToggleFilterSheetCommand.Execute(parameter: null);
        window.UpdateLayout();
        AssertFilterLayout(view, scale);
        window.Close();
    }

    private static void AssertFilterLayout(MainView view, double scale)
    {
        Button[] filters = [.. view.Named<WrapPanel>("FilterGrid").Children.OfType<Button>()];
        Assert.Equal(4, filters.Length);
        foreach (Button filter in filters)
        {
            TextBlock shown = filter.GetVisualDescendants().OfType<TextBlock>().Single();
            Rect bounds = BoundsIn(view, filter);

            Assert.True(filter.IsEffectivelyVisible);
            Assert.True(bounds.Left >= 16 && bounds.Right <= view.Bounds.Width - 16, $"{shown.Text} leaves the sheet at {scale.ToString(CultureInfo.InvariantCulture)}x.");
            Assert.True(BoundsIn(view, shown).Right <= bounds.Right, $"{shown.Text} must fit at {scale.ToString(CultureInfo.InvariantCulture)}x.");
        }
    }

    private static void AssertBrushColor(string expected, IBrush? actual)
    {
        SolidColorBrush brush = Assert.IsType<SolidColorBrush>(actual);
        Assert.Equal(Color.Parse(expected), brush.Color);
    }

    private static Rect BoundsIn(MainView view, Control control)
    {
        Point origin = control.TranslatePoint(default, view)!.Value;
        return new Rect(origin, control.Bounds.Size);
    }

    private sealed class OneBookStore : IBookStore
    {
        public LibrarySnapshot Read()
        {
            return new([new Book(Guid.NewGuid(), "Middlemarch", "George Eliot")], []);
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            throw new InvalidOperationException("The library view test must not save books.");
        }
    }

    private sealed class EmptyStore : IBookStore
    {
        public LibrarySnapshot Read()
        {
            return new([], []);
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            throw new InvalidOperationException("The library view test must not save books.");
        }
    }

}
