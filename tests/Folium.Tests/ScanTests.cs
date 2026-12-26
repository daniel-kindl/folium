using Avalonia.Controls;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.Search;
using Folium.ViewModels;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class ScanTests
{
    private readonly FakeOpenLibrary _provider = new();
    private readonly FakeBarcodeScanner _scanner = new();

    [Fact]
    public async Task ABookBarcodeSendsTheSameRequestAsTheTypedNumber()
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "9780441172719");
        FindViewModel find = Find();

        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal("9780441172719", find.Query);
        Assert.Equal(["search 9780441172719 1"], _provider.Requests);
        Assert.Equal(("", 1), (find.ScanMessage, find.Results.Count));
    }

    [Fact]
    public async Task AScanReplacesTheTextAndItsResults()
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "9780441172719");
        FindViewModel find = Find();
        find.Query = "Emma";
        await find.SearchAsync().ConfigureAwait(true);

        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal(["search Emma 1", "search 9780441172719 1"], _provider.Requests);
        _ = Assert.Single(find.Results);
    }

    [Theory]
    [InlineData("4006381333931")]
    [InlineData("9780441172710")]
    [InlineData("9790260000438")]
    [InlineData("")]
    public async Task AnotherBarcodeSendsNothing(string code)
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, code);
        FindViewModel find = Find();
        find.Query = "Emma";

        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal("This is not the barcode of a book. Look for a number that starts with 978 or 979.", find.ScanMessage);
        Assert.Equal("Emma", find.Query);
        Assert.Empty(_provider.Requests);
    }

    [Theory]
    [InlineData(BarcodeScanOutcome.Canceled, "")]
    [InlineData(BarcodeScanOutcome.Downloading, "The scanner is downloading. Try again in a moment.")]
    [InlineData(BarcodeScanOutcome.NoCamera, "Allow camera access for Google Play services to scan.")]
    [InlineData(BarcodeScanOutcome.Failed, "The scanner did not start. Type the ISBN instead.")]
    public async Task AScanWithoutACodeKeepsTheTextAndTheResults(BarcodeScanOutcome outcome, string message)
    {
        _scanner.Answer = new BarcodeScan(outcome);
        FindViewModel find = Find();
        find.Query = "Dune";
        await find.SearchAsync().ConfigureAwait(true);

        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal(("Dune", message, 1), (find.Query, find.ScanMessage, find.Results.Count));
        _ = Assert.Single(_provider.Requests);
    }

    [Fact]
    public async Task AnUnexpectedFailureShowsTheFailureText()
    {
        _scanner.Failure = new InvalidOperationException("The platform failed.");
        FindViewModel find = Find();

        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal("The scanner did not start. Type the ISBN instead.", find.ScanMessage);
    }

    [Fact]
    public async Task TypingRemovesTheMessage()
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Failed);
        FindViewModel find = Find();
        await find.ScanAsync().ConfigureAwait(true);

        find.Query = "D";

        Assert.Equal("", find.ScanMessage);
    }

    [Fact]
    public async Task ASearchRemovesTheMessage()
    {
        FindViewModel find = Find();
        find.Query = "Dune";
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Failed);
        await find.ScanAsync().ConfigureAwait(true);

        await find.SearchAsync().ConfigureAwait(true);

        Assert.Equal("", find.ScanMessage);
    }

    [Fact]
    public async Task ASecondTapStartsNoSecondScan()
    {
        _scanner.Gate = new TaskCompletionSource();
        FindViewModel find = Find();
        Task first = find.ScanAsync();

        await find.ScanAsync().ConfigureAwait(true);
        _scanner.Gate.SetResult();
        await first.ConfigureAwait(true);
        await find.ScanAsync().ConfigureAwait(true);

        Assert.Equal(2, _scanner.Scans);
    }

    [Fact]
    public async Task ACodeAfterTheScreenClosedIsIgnored()
    {
        _scanner.Gate = new TaskCompletionSource();
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "9780441172719");
        LibraryViewModel library = StackScreen.Open(_provider, _scanner);
        library.FindOrAddCommand.Execute(parameter: null);
        Task scan = library.Add.Find.ScanAsync();

        Assert.True(library.GoBack());
        _scanner.Gate.SetResult();
        await scan.ConfigureAwait(true);

        Assert.Equal("", library.Add.Find.Query);
        Assert.Empty(_provider.Requests);
    }

    [Fact]
    public void ClosingTheScreenKeepsTheCameraClosed()
    {
        _scanner.Gate = new TaskCompletionSource();
        LibraryViewModel library = StackScreen.Open(_provider, _scanner);
        library.FindOrAddCommand.Execute(parameter: null);
        library.Add.Find.ScanCommand.Execute(parameter: null);
        Assert.False(_scanner.WasCanceled);

        Assert.True(library.GoBack());

        Assert.True(_scanner.WasCanceled);
    }

    [Theory]
    [InlineData(BarcodeScanOutcome.Code, "9780441172719")]
    [InlineData(BarcodeScanOutcome.Failed, "")]
    public async Task NewTextReplacesAWaitingScan(BarcodeScanOutcome outcome, string code)
    {
        _scanner.Gate = new TaskCompletionSource();
        _scanner.Answer = new BarcodeScan(outcome, code);
        FindViewModel find = Find();
        Task scan = find.ScanAsync();

        find.Query = "Emma";
        bool wasCanceled = _scanner.WasCanceled;
        _scanner.Gate.SetResult();
        await scan.ConfigureAwait(true);

        Assert.True(wasCanceled);
        Assert.Equal(("Emma", ""), (find.Query, find.ScanMessage));
        Assert.Empty(_provider.Requests);
    }

    [Theory]
    [InlineData(BarcodeScanOutcome.Code, "9780441172719")]
    [InlineData(BarcodeScanOutcome.Failed, "")]
    public async Task ASearchReplacesAWaitingScan(BarcodeScanOutcome outcome, string code)
    {
        _scanner.Gate = new TaskCompletionSource();
        _scanner.Answer = new BarcodeScan(outcome, code);
        FindViewModel find = Find();
        find.Query = "Emma";
        Task scan = find.ScanAsync();

        await find.SearchAsync().ConfigureAwait(true);
        bool wasCanceled = _scanner.WasCanceled;
        _scanner.Gate.SetResult();
        await scan.ConfigureAwait(true);

        Assert.True(wasCanceled);
        Assert.Equal(("Emma", ""), (find.Query, find.ScanMessage));
        Assert.Equal(["search Emma 1"], _provider.Requests);
        _ = Assert.Single(find.Results);
    }

    [Theory]
    [InlineData(BarcodeScanOutcome.Code, "9780441172719")]
    [InlineData(BarcodeScanOutcome.Failed, "")]
    public async Task ARetryReplacesAWaitingScan(BarcodeScanOutcome outcome, string code)
    {
        _scanner.Gate = new TaskCompletionSource();
        _scanner.Answer = new BarcodeScan(outcome, code);
        _provider.Failure = new SearchException("Open Library failed.");
        FindViewModel find = Find();
        find.Query = "Emma";
        await find.SearchAsync().ConfigureAwait(true);
        _provider.Failure = null;
        Task scan = find.ScanAsync();

        find.RetryCommand.Execute(parameter: null);
        bool wasCanceled = _scanner.WasCanceled;
        _scanner.Gate.SetResult();
        await scan.ConfigureAwait(true);

        Assert.True(wasCanceled);
        Assert.Equal(("Emma", "", 1), (find.Query, find.ScanMessage, find.Results.Count));
        Assert.Equal(["search Emma 1", "search Emma 1"], _provider.Requests);
    }

    [Theory]
    [InlineData(BarcodeScanOutcome.Code, "9780441172719")]
    [InlineData(BarcodeScanOutcome.Failed, "")]
    public async Task AnotherPageReplacesAWaitingScan(BarcodeScanOutcome outcome, string code)
    {
        _scanner.Gate = new TaskCompletionSource();
        _scanner.Answer = new BarcodeScan(outcome, code);
        _provider.HasAnotherPage = true;
        FindViewModel find = Find();
        find.Query = "Emma";
        await find.SearchAsync().ConfigureAwait(true);
        Task scan = find.ScanAsync();

        find.ShowMoreCommand.Execute(parameter: null);
        bool wasCanceled = _scanner.WasCanceled;
        _scanner.Gate.SetResult();
        await scan.ConfigureAwait(true);

        Assert.True(wasCanceled);
        Assert.Equal(("Emma", "", 2), (find.Query, find.ScanMessage, find.Results.Count));
        Assert.Equal(["search Emma 1", "search Emma 2"], _provider.Requests);
    }

    [Fact]
    public async Task AScanCanStartAfterAReplacedOne()
    {
        TaskCompletionSource old = new();
        _scanner.Gate = old;
        FindViewModel find = Find();
        Task replaced = find.ScanAsync();
        find.Query = "Emma";
        _scanner.Gate = null;
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "9780441172719");

        await find.ScanAsync().ConfigureAwait(true);
        old.SetResult();
        await replaced.ConfigureAwait(true);

        Assert.Equal("9780441172719", find.Query);
        Assert.Equal(["search 9780441172719 1"], _provider.Requests);
    }

    [Fact]
    public void WithoutAScannerThereIsNoScan()
    {
        Assert.False(new FindViewModel(_provider).CanScan);
        _scanner.IsAvailable = false;
        Assert.False(Find().CanScan);
        _scanner.IsAvailable = true;
        Assert.True(Find().CanScan);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheButtonScansAndASavedBookWithTheIsbnShows(double scale)
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "9780441172719");
        BookMetadata metadata = new("/works/OL1W", "/books/OL1M", "", "", "0441172717", "", "", "", CoverId: null, ReadOnlyMemory<byte>.Empty);
        Book saved = new(Guid.NewGuid(), "Dune", "Frank Herbert", metadata: metadata);
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.FindOrAddCommand.Execute(parameter: null);
            screen.Update();
            screen.AssertFits();

            screen.Press("Scan barcode");

            Assert.Contains("In your library", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.Contains("From Open Library", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
        }, scale, StackScreen.Open(_provider, _scanner, saved)).ConfigureAwait(true);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheMessageIsOnTheScreen(double scale)
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "4006381333931");
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.FindOrAddCommand.Execute(parameter: null);
            screen.Update();

            screen.Press("Scan barcode");

            Assert.Contains(screen.Library.Add.Find.ScanMessage, screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
        }, scale, StackScreen.Open(_provider, _scanner)).ConfigureAwait(true);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheMessageShowsOverAScrolledList(double scale)
    {
        _scanner.Answer = new BarcodeScan(BarcodeScanOutcome.Code, "4006381333931");
        _provider.Works = [.. Enumerable.Repeat(_provider.Works[0], 20)];
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.FindOrAddCommand.Execute(parameter: null);
            screen.Library.Add.Find.Query = "Dune";
            screen.Library.Add.Find.SearchCommand.Execute(parameter: null);
            screen.Update();
            ScrollViewer list = screen.View.Named<ScrollViewer>("FindScroll");
            list.ScrollToEnd();
            screen.Update();
            Assert.True(list.Offset.Y > 0);

            screen.Press("Scan barcode");

            TextBlock message = screen.View.GetVisualDescendants().OfType<TextBlock>()
                .Single(text => string.Equals(text.Text, screen.Library.Add.Find.ScanMessage, StringComparison.Ordinal));
            Assert.InRange(screen.BoundsOf(message).Top, 0, 800 - message.Bounds.Height);
            Assert.True(list.Offset.Y > 0);
        }, scale, StackScreen.Open(_provider, _scanner)).ConfigureAwait(true);
    }

    [Fact]
    public async Task ThePhoneWithoutPlayServicesShowsNoButton()
    {
        _scanner.IsAvailable = false;
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.FindOrAddCommand.Execute(parameter: null);
            screen.Update();

            Assert.Equal(0, screen.View.VisibleText().Count(text => text.Contains("Scan", StringComparison.Ordinal)));
            _ = Assert.Throws<InvalidOperationException>(() => screen.View.VisibleButton("Scan barcode"));
        }, 1, StackScreen.Open(_provider, _scanner)).ConfigureAwait(true);
    }

    private FindViewModel Find()
    {
        return new FindViewModel(_provider, _scanner);
    }
}
