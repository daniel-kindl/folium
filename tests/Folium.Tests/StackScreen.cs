using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

/// <summary>The app on a phone screen with a library in memory, for tests of the Stack screens.</summary>
/// <param name="view">The view that shows the library.</param>
/// <param name="window">The window that holds the view.</param>
/// <param name="library">The library on the screen.</param>
internal sealed class StackScreen(MainView view, Window window, LibraryViewModel library)
{
    public static readonly Guid ShelfId = Guid.NewGuid();

    private static readonly DateTimeOffset Now = new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero);

    public MainView View { get; } = view;

    public LibraryViewModel Library { get; } = library;

    public static LibraryViewModel Open(params Book[] books)
    {
        return LibraryViewModel.Open(new MemoryStore(books), clock: new LocalClock(Now, TimeSpan.Zero));
    }

    public static async Task ShowAsync(Action<StackScreen> test, double scale, params Book[] books)
    {
        HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await using (session.ConfigureAwait(false))
        {
            await session.Dispatch(() => Show(test, scale, books), TestContext.Current.CancellationToken).ConfigureAwait(false);
        }
    }

    private static void Show(Action<StackScreen> test, double scale, Book[] books)
    {
        App app = Assert.IsType<App>(Application.Current);
        app.ApplySystemFontScale(scale);
        try
        {
            LibraryViewModel library = Open(books);
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 360, Height = 800 };
            window.Show();
            window.UpdateLayout();
            test(new StackScreen(view, window, library));
            window.Close();
        }
        finally
        {
            app.ApplySystemFontScale(1);
        }
    }

    public void Press(string accessibleName)
    {
        Tap(View.VisibleButton(accessibleName));
    }

    /// <summary>Presses an item in the open menu.</summary>
    /// <param name="header">The text of the item.</param>
    public void Choose(string header)
    {
        Tap(window.GetVisualDescendants().OfType<MenuItem>().Single(item => Equals(item.Header, header)));
    }

    /// <summary>The accessible names of the buttons in the open date picker.</summary>
    /// <param name="picker">The picker to open.</param>
    public string?[] OpenPicker(DatePicker picker)
    {
        Tap(picker);
        return [.. window.GetVisualDescendants().OfType<DatePickerPresenter>().Single().GetVisualDescendants().OfType<Button>()
            .Where(button => button is not RepeatButton && button.IsEffectivelyVisible).Select(AutomationProperties.GetName)];
    }

    /// <summary>Presses with a pointer, so a layer in front of the control makes the test fail.</summary>
    /// <param name="control">The control to press.</param>
    private void Tap(Control control)
    {
        control.BringIntoView();
        window.UpdateLayout();
        Point center = control.TranslatePoint(new Rect(control.Bounds.Size).Center, window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        window.MouseUp(center, MouseButton.Left);
        window.UpdateLayout();
    }

    /// <summary>Types over the text of a field, as the keyboard does.</summary>
    /// <param name="field">The name of the field.</param>
    /// <param name="text">The text to type.</param>
    public void Type(string field, string text)
    {
        TextBox box = View.Named<TextBox>(field);
        Assert.True(box.Focus());
        box.SelectAll();
        window.KeyTextInput(text);
        window.UpdateLayout();
    }

    public void Update()
    {
        window.UpdateLayout();
    }

    public Rect BoundsOf(Control control)
    {
        return new Rect(control.TranslatePoint(default, View)!.Value, control.Bounds.Size);
    }

    private sealed class MemoryStore(Book[] books) : IBookStore
    {
        private LibrarySnapshot _snapshot = new(books, [new Shelf(ShelfId, "Favourites")]);

        public LibrarySnapshot Read()
        {
            return _snapshot;
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _snapshot = snapshot;
        }
    }
}
