using System.Windows.Input;
using Folium.Books;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>The way from a search to a saved book: the search, then the book that is being added.</summary>
public sealed class AddFlow : ObservableModel
{
    private static readonly IBookSearch OpenLibraryProvider = new OpenLibrary(new HttpClient());

    private readonly IBookSearch _provider;
    private readonly Action<object?> _start;
    private readonly CoverSettings _covers;

    /// <summary>Creates a closed flow.</summary>
    /// <param name="provider">The metadata provider. Null uses Open Library.</param>
    /// <param name="covers">Whether covers are kept.</param>
    /// <param name="scanner">Reads the barcode of a book. Null offers no scan.</param>
    /// <param name="start">Called with a <see cref="SearchResult"/>, or null for a book by hand.</param>
    internal AddFlow(IBookSearch? provider, CoverSettings covers, IBarcodeScanner? scanner, Action<object?> start)
    {
        _provider = provider ?? OpenLibraryProvider;
        _covers = covers;
        _start = start;
        Find = new FindViewModel(_provider, scanner);
    }

    /// <summary>Starts a book from a search result. The parameter is a <see cref="SearchResult"/>.</summary>
    public ICommand AddResultCommand => field ??= new RelayCommand(_start, result => result is SearchResult);

    /// <summary>Starts a book by hand.</summary>
    public ICommand AddByHandCommand => field ??= new RelayCommand(_ => _start(null), _ => true);

    /// <summary>The search for saved books and Open Library.</summary>
    public FindViewModel Find { get; }

    /// <summary>The book that is being added. Null when no book is.</summary>
    public AddBookViewModel? Book { get; private set; }

    /// <summary>The words of the app bar while a book is being added.</summary>
    public string? Heading => Book?.Heading;

    /// <summary>Starts a book.</summary>
    /// <param name="library">The library that saves the book.</param>
    /// <param name="shelves">The shelf choices.</param>
    /// <param name="reading">Asks for the finish date.</param>
    /// <param name="result">The <see cref="SearchResult"/>, or null for a book by hand.</param>
    /// <param name="added">Called with the saved book.</param>
    internal void Start(PersonalLibrary library, ShelvesViewModel shelves, ReadingViewModel reading, object? result, Action<Book> added)
    {
        AddBookViewModel book = new(library, new AddCover(_provider, _covers), _provider, shelves, reading, (result as SearchResult)?.Work, added);
        book.PropertyChanged += (_, args) =>
        {
            if (string.Equals(args.PropertyName, nameof(AddBookViewModel.Heading), StringComparison.Ordinal))
            {
                Raise(nameof(Heading));
            }
        };
        SetBook(book);
        _ = book.StartAsync();
    }

    /// <summary>Goes one step back in the book. Returns false when the book was closed.</summary>
    internal bool GoBack()
    {
        if (Book?.GoBack() == true)
        {
            return true;
        }

        Close();
        return false;
    }

    /// <summary>Closes the book and stops its requests.</summary>
    internal void Close()
    {
        Book?.Stop();
        SetBook(book: null);
    }

    private void SetBook(AddBookViewModel? book)
    {
        Book = book;
        Raise(nameof(Book), nameof(Heading));
    }
}
