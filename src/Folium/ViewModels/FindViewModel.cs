using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Input;
using Folium.Books;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One search for saved books and Open Library. Saved books appear while the person types.</summary>
public sealed class FindViewModel : ObservableModel
{
    private const string TITLE_ORDER = "title-asc";

    private readonly IBookSearch _provider;
    private readonly IBarcodeScanner? _scanner;
    private readonly OnlineCovers _covers;
    private int _page;
    private CancellationTokenSource? _scan;

    /// <summary>Creates an empty search.</summary>
    /// <param name="provider">The metadata provider.</param>
    /// <param name="scanner">Reads the barcode of a book. Null offers no scan.</param>
    public FindViewModel(IBookSearch provider, IBarcodeScanner? scanner = null)
    {
        _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        _scanner = scanner;
        _covers = new OnlineCovers(provider);
        Online.PropertyChanged += (_, _) => RaiseResults();
    }

    /// <summary>Searches Open Library for the entered text.</summary>
    public ICommand SearchCommand => field ??= new RelayCommand(_ => _ = SearchAsync(), _ => true);

    /// <summary>Scans the barcode of a book and searches for it.</summary>
    public ICommand ScanCommand => field ??= new RelayCommand(_ => _ = ScanAsync(), _ => true);

    /// <summary>Adds the next result page to the list.</summary>
    public ICommand ShowMoreCommand => field ??= new RelayCommand(_ => _ = ShowMoreAsync(), _ => true);

    /// <summary>Runs the failed request again.</summary>
    public ICommand RetryCommand => field ??= new RelayCommand(_ => _ = RetryAsync(), _ => true);

    /// <summary>Removes the text.</summary>
    public ICommand ClearCommand => field ??= new RelayCommand(_ => Query = "", _ => true);

    private IReadOnlyList<Book> Books { get; set; } = [];

    private bool HasAnotherPage { get; set; }

    /// <summary>The Open Library request.</summary>
    public OnlineLoad Online { get; } = new();

    /// <summary>The entered title, author or ISBN. A change removes the results of the previous text.</summary>
    public string Query
    {
        get;
        set
        {
            string text = value ?? "";
            if (string.Equals(field, text, StringComparison.Ordinal))
            {
                return;
            }

            field = text;
            Raise(nameof(Query));
            RemoveResults();
            ShowSaved();
        }
    } = "";

    /// <summary>True when this phone can scan a barcode.</summary>
    public bool CanScan => _scanner?.IsAvailable == true;

    /// <summary>The reason why a scan gave no book. Empty when there is none.</summary>
    public string ScanMessage
    {
        get;
        private set
        {
            field = value;
            Raise(nameof(ScanMessage));
        }
    } = "";

    /// <summary>The saved books that match the text.</summary>
    public IReadOnlyList<BookRow> Saved { get; private set; } = [];

    /// <summary>The Open Library books that match the submitted text.</summary>
    public ObservableCollection<SearchResult> Results { get; } = [];

    /// <summary>True when the field holds text.</summary>
    public bool HasQuery => Query.Trim().Length > 0;

    /// <summary>True when a saved book matches the text.</summary>
    public bool HasSaved => Saved.Count > 0;

    /// <summary>True when no saved book matches the text.</summary>
    public bool HasNoSaved => HasQuery && !HasSaved;

    /// <summary>True when the text was sent to Open Library.</summary>
    public bool WasSubmitted { get; private set; }

    /// <summary>True when the text can be sent to Open Library.</summary>
    public bool CanSubmit => HasQuery && !WasSubmitted;

    /// <summary>The words on the button that sends the text.</summary>
    public string SubmitLabel => $"Search Open Library for “{Query.Trim()}”";

    /// <summary>True when Open Library answered without a match.</summary>
    public bool HasNoResults => WasSubmitted && Results.Count == 0 && !Online.IsBusy && !Online.HasFailed;

    /// <summary>True when the next result page can be loaded.</summary>
    public bool CanShowMore => HasAnotherPage && !Online.IsBusy && !Online.HasFailed;

    /// <summary>Sends the text to Open Library. Blank text sends nothing.</summary>
    public Task SearchAsync()
    {
        if (!HasQuery)
        {
            return Task.CompletedTask;
        }

        RemoveResults();
        WasSubmitted = true;
        return LoadAsync(1);
    }

    /// <summary>Opens the scanner. The barcode of a book becomes the text and starts the search.</summary>
    public async Task ScanAsync()
    {
        if (_scanner is null || _scan is not null)
        {
            return;
        }

        using CancellationTokenSource scan = new();
        _scan = scan;
        ScanMessage = "";
        BarcodeScan answer = await ReadBarcodeAsync(_scanner, scan.Token).ConfigureAwait(true);

        // The person left the search or started another one before the scanner answered.
        if (!ReferenceEquals(_scan, scan))
        {
            return;
        }

        _scan = null;
        string? isbn = Isbn.Read(answer.Code);
        if (isbn is null)
        {
            ScanMessage = Describe(answer.Outcome);
            return;
        }

        Query = isbn;
        await SearchAsync().ConfigureAwait(true);
    }

    /// <summary>Adds the next result page under the current results.</summary>
    public Task ShowMoreAsync()
    {
        if (!CanShowMore)
        {
            return Task.CompletedTask;
        }

        StopScan();
        return LoadAsync(_page + 1);
    }

    /// <summary>Takes the current saved books and updates the matches.</summary>
    /// <param name="books">The saved books.</param>
    internal void UseBooks(IReadOnlyList<Book> books)
    {
        Books = books;
        ShowSaved();
    }

    /// <summary>Loads the covers on the screen again after <see cref="Stop"/>.</summary>
    internal void Resume()
    {
        _covers.Resume();
        Raise(nameof(CanScan));
    }

    /// <summary>Stops the running request and the waiting covers. The text and the results stay.</summary>
    internal void Stop()
    {
        _covers.Stop();
        StopScan();
        if (Online.IsBusy)
        {
            WasSubmitted = Results.Count > 0;
            Online.Cancel();
        }
    }

    private static async Task<BarcodeScan> ReadBarcodeAsync(IBarcodeScanner scanner, CancellationToken cancellation)
    {
        try
        {
            return await scanner.ScanAsync(cancellation).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Nobody awaits a scan. Without a message the button would look dead.
            Trace.TraceError(exception.ToString());
            return new BarcodeScan(BarcodeScanOutcome.Failed);
        }
    }

    private static string Describe(BarcodeScanOutcome outcome)
    {
        return outcome switch
        {
            BarcodeScanOutcome.Canceled => "",
            BarcodeScanOutcome.Code => "This is not the barcode of a book. Look for a number that starts with 978 or 979.",
            BarcodeScanOutcome.Downloading => "The scanner is downloading. Try again in a moment.",
            BarcodeScanOutcome.NoCamera => "Allow camera access for Google Play services to scan.",
            BarcodeScanOutcome.Failed => "The scanner did not start. Type the ISBN instead.",
            _ => throw new ArgumentOutOfRangeException(nameof(outcome), "The scan outcome is not a defined value."),
        };
    }

    private Task RetryAsync()
    {
        StopScan();
        return Online.RetryAsync();
    }

    private Task LoadAsync(int page)
    {
        string text = Query.Trim();
        return Online.RunAsync(async token =>
        {
            SearchPage<SearchWork> found = await _provider.SearchAsync(text, page, token).ConfigureAwait(true);
            return () => Add(found, page);
        });
    }

    private void Add(SearchPage<SearchWork> found, int page)
    {
        _page = page;
        HasAnotherPage = found.HasAnotherPage;
        foreach (SearchWork work in found.Items)
        {
            Results.Add(new SearchResult(work, _covers.Add(work.Suggested?.CoverId)));
        }
    }

    /// <summary>Ignores the answer of a waiting scan and removes the message.</summary>
    private void StopScan()
    {
        CancellationTokenSource? scan = _scan;
        _scan = null;
        scan?.Cancel();
        ScanMessage = "";
    }

    private void RemoveResults()
    {
        StopScan();
        _covers.Clear();
        Results.Clear();
        WasSubmitted = false;
        HasAnotherPage = false;
        Online.Cancel();
    }

    private void ShowSaved()
    {
        Saved = HasQuery
            ? [.. LibraryQuery.Apply(Books, status: null, shelfId: null, Query, TITLE_ORDER)
                .Select(book => BookRow.Create(book, ReadingStatusText.Label(book.Status), shelves: null))]
            : [];
        Raise(nameof(Saved), nameof(HasQuery), nameof(HasSaved), nameof(HasNoSaved), nameof(SubmitLabel), nameof(CanSubmit));
    }

    private void RaiseResults()
    {
        Raise(nameof(WasSubmitted), nameof(CanSubmit), nameof(HasNoResults), nameof(CanShowMore));
    }
}
