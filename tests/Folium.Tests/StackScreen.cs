using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.Search;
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
        return Open(search: null, books);
    }

    /// <summary>Opens a library in memory with a fake Open Library.</summary>
    /// <param name="search">The metadata provider.</param>
    /// <param name="books">The saved books.</param>
    public static LibraryViewModel Open(IBookSearch? search, params Book[] books)
    {
        return Open(search, updates: null, books);
    }

    /// <summary>Opens a library in memory with update controls.</summary>
    /// <param name="search">The metadata provider.</param>
    /// <param name="updates">The update controls.</param>
    /// <param name="books">The saved books.</param>
    public static LibraryViewModel Open(IBookSearch? search, UpdateViewModel? updates, params Book[] books)
    {
        return LibraryViewModel.Open(new MemoryStore(books), search, updates, clock: new LocalClock(Now, TimeSpan.Zero));
    }

    /// <summary>Opens a library in memory with a barcode scanner.</summary>
    /// <param name="search">The metadata provider.</param>
    /// <param name="scanner">The scanner.</param>
    /// <param name="books">The saved books.</param>
    public static LibraryViewModel Open(IBookSearch? search, IBarcodeScanner scanner, params Book[] books)
    {
        return LibraryViewModel.Open(new MemoryStore(books), scanner, search, clock: new LocalClock(Now, TimeSpan.Zero));
    }

    public static Task ShowAsync(Action<StackScreen> test, double scale, params Book[] books)
    {
        return ShowAsync(test, scale, search: null, books);
    }

    public static Task ShowAsync(Action<StackScreen> test, double scale, IBookSearch? search, params Book[] books)
    {
        return ShowAsync(test, scale, Open(search, books));
    }

    /// <summary>Shows a library that is already open.</summary>
    /// <param name="test">The test.</param>
    /// <param name="scale">The text scale.</param>
    /// <param name="library">The library to show.</param>
    public static async Task ShowAsync(Action<StackScreen> test, double scale, LibraryViewModel library)
    {
        ViewSearch.RequireViewCollection();
        HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await using (session.ConfigureAwait(false))
        {
            ITestOutputHelper? output = TestContext.Current.TestOutputHelper;
            await session.Dispatch(() => Show(test, scale, library, output), TestContext.Current.CancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>Shows a library in the session that is running.</summary>
    /// <param name="test">The test.</param>
    /// <param name="scale">The text scale.</param>
    /// <param name="library">The library to show.</param>
    /// <param name="output">The test output for a failure. Null uses the output of the current test.</param>
    public static void Show(Action<StackScreen> test, double scale, LibraryViewModel library, ITestOutputHelper? output = null)
    {
        App app = Assert.IsType<App>(Application.Current);
        app.ApplySystemFontScale(scale);
        try
        {
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 360, Height = 800 };
            window.Show();
            window.UpdateLayout();
            ScreenReport.OnFailure(window, output ?? TestContext.Current.TestOutputHelper, () => test(new StackScreen(view, window, library)));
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

    /// <summary>Presses a button of one part of the screen.</summary>
    /// <param name="part">The part to search.</param>
    /// <param name="accessibleName">The name of the button.</param>
    public void PressIn(Control part, string accessibleName)
    {
        Tap(part.VisibleButton(accessibleName));
    }

    /// <summary>Presses an item in the open menu.</summary>
    /// <param name="header">The text of the item.</param>
    public void Choose(string header)
    {
        Tap(window.GetVisualDescendants().OfType<MenuItem>().Single(item => Equals(item.Header, header)));
    }

    /// <summary>Presses a button that can be in a menu over the screen.</summary>
    /// <param name="accessibleName">The name of the button.</param>
    public void PressInMenu(string accessibleName)
    {
        Tap(window.VisibleButton(accessibleName));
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

    /// <summary>Presses Enter in the field that has the focus.</summary>
    public void PressEnter()
    {
        window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
        window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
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

    /// <summary>Checks the size and the distance of the buttons, that a screen reader hears each name and selected choice, and that no text is cut, covered or outside the screen.</summary>
    public void AssertFits()
    {
        Assert.Empty(View.CrowdedButtons());
        Assert.Empty(View.SmallButtons());
        Assert.Empty(View.SilentChoices());
        Assert.Empty(View.HiddenNames());
        Assert.Empty(View.CutText());
        Assert.Empty(View.OverlappingText());
        Assert.Empty(OutsideTheScreen());
        Assert.Empty(View.ExtraFilledButtons());
    }

    /// <summary>The texts that are partly left or right of the screen.</summary>
    public string[] OutsideTheScreen()
    {
        return [.. View.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && BoundsOf(text) is { Width: > 0 } bounds && (bounds.Right > 360 || bounds.Left < 0)).Select(text => text.Text ?? "")];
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
