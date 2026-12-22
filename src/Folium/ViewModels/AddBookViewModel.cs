using System.Diagnostics;
using System.Windows.Input;
using Folium.Books;
using Folium.Search;
using Folium.Storage;

namespace Folium.ViewModels;

/// <summary>A book that is not saved yet, from a search result or by hand.</summary>
public sealed class AddBookViewModel : ObservableModel
{
    private readonly PersonalLibrary _library;
    private readonly IBookSearch _provider;
    private readonly ReadingViewModel _reading;
    private readonly SearchWork? _work;
    private readonly Action<Book> _added;
    private SearchEdition? _edition;
    private bool _isSaved;

    /// <summary>Starts a book.</summary>
    /// <param name="library">The library that saves the book.</param>
    /// <param name="cover">The cover, without an edition yet.</param>
    /// <param name="provider">The metadata provider.</param>
    /// <param name="shelves">The shelf choices of the new book.</param>
    /// <param name="reading">Asks for the finish date.</param>
    /// <param name="work">The search result. Null starts a book by hand.</param>
    /// <param name="added">Called with the saved book.</param>
    internal AddBookViewModel(PersonalLibrary library, AddCover cover, IBookSearch provider, ShelvesViewModel shelves, ReadingViewModel reading, SearchWork? work, Action<Book> added)
    {
        _library = library;
        Cover = cover;
        _provider = provider;
        Shelves = shelves;
        _reading = reading;
        _work = work;
        _added = added;
        IsByHand = work is null;
        ShowFields = IsByHand;
        shelves.BeginMembership(book: null);
        Loading.PropertyChanged += (_, _) => Raise(nameof(ShowForm));
    }

    /// <summary>Selects the reading status. The parameter is a <see cref="ReadingStatus"/>.</summary>
    public ICommand SelectStatusCommand => field ??= new RelayCommand(status => SelectStatus((ReadingStatus)status!), status => status is ReadingStatus);

    /// <summary>Shows the fields for the title and the other details.</summary>
    public ICommand EditDetailsCommand => field ??= new RelayCommand(_ => OpenFields(), _ => true);

    /// <summary>Opens the edition list.</summary>
    public ICommand ChooseEditionCommand => field ??= new RelayCommand(_ => _ = ChooseEditionAsync(), _ => _work is not null);

    /// <summary>Loads the edition again.</summary>
    public ICommand RetryCommand => field ??= new RelayCommand(_ => _ = Loading.RetryAsync(), _ => true);

    /// <summary>Goes on without the edition. The title and the author stay.</summary>
    public ICommand AddByHandCommand => field ??= new RelayCommand(_ => ContinueByHand(), _ => true);

    /// <summary>Saves the book. A finished book first gets the finish question.</summary>
    public ICommand SaveCommand => field ??= new RelayCommand(_ => Save(), _ => true);

    /// <summary>The request for the edition.</summary>
    public OnlineLoad Loading { get; } = new();

    /// <summary>The cover, and the question whether covers are kept.</summary>
    public AddCover Cover { get; }

    /// <summary>The open edition list. Null when it is closed.</summary>
    public EditionsViewModel? Editions { get; private set; }

    /// <summary>The shelf choices.</summary>
    public ShelvesViewModel Shelves { get; }

    /// <summary>The words of the app bar.</summary>
    public string Heading => (ShowEditions, IsByHand) switch
    {
        (true, _) => "Editions",
        (_, true) => "Add by hand",
        _ => "Add book",
    };

    /// <summary>True when the person enters the book without an edition.</summary>
    public bool IsByHand { get; private set; }

    /// <summary>True when the edition list is open.</summary>
    public bool ShowEditions => Editions is not null;

    /// <summary>True when the book can be edited and saved.</summary>
    public bool ShowForm => !ShowEditions && !Loading.IsBusy && !Loading.HasFailed;

    /// <summary>True when the text fields are open.</summary>
    public bool ShowFields { get; private set; }

    /// <summary>True when the title and the author are shown as plain text.</summary>
    public bool ShowSummary => !ShowFields;

    /// <summary>True when the text fields for the details of the edition are open.</summary>
    public bool ShowDetailFields => ShowFields && Details is not null;

    /// <summary>The other details of the edition. Null for a book by hand.</summary>
    public BookMetadataEditor? Details { get; private set; }

    /// <summary>The language and the date of the edition.</summary>
    public string EditionLabel => _edition is null ? "" : EditionChoice.Label(_edition);

    /// <summary>The publisher of the edition.</summary>
    public string EditionPublisher => _edition?.Publisher ?? "";

    /// <summary>The spoken name of the button that opens the edition list.</summary>
    public string EditionAccessibleName => string.Join(", ", new[] { "Edition", EditionLabel, EditionPublisher }.Where(part => part.Length > 0));

    /// <summary>The title.</summary>
    public string Title
    {
        get;
        set => SetText(ref field, value, nameof(Title));
    } = "";

    /// <summary>The author.</summary>
    public string Author
    {
        get;
        set => SetText(ref field, value, nameof(Author));
    } = "";

    /// <summary>The page count. Blank when it is not known.</summary>
    public string PagesText
    {
        get;
        set => SetText(ref field, value, nameof(PagesText));
    } = "";

    /// <summary>The reading status of the new book.</summary>
    public ReadingStatus Status { get; private set; }

    /// <summary>The three reading statuses.</summary>
    public IReadOnlyList<StatusChoice> Statuses => [.. Enum.GetValues<ReadingStatus>().Select(status => new StatusChoice(status, status == Status))];

    /// <summary>The message for a missing title or author. Empty when there is none.</summary>
    public string InputError { get; private set; } = "";

    /// <summary>The message for a wrong page count. Empty when there is none.</summary>
    public string PagesError { get; private set; } = "";

    /// <summary>The message for a book that could not be saved. Empty when there is none.</summary>
    public string SaveError { get; private set; } = "";

    /// <summary>Loads the suggested edition, or opens the edition list without one.</summary>
    internal Task StartAsync()
    {
        return _work switch
        {
            null => Task.CompletedTask,
            { Suggested: SearchEdition suggested } => LoadEditionAsync(suggested.Key),
            _ => ChooseEditionAsync(),
        };
    }

    /// <summary>Closes the edition list. Returns false when the person can leave the screen.</summary>
    internal bool GoBack()
    {
        if (Cover.Cancel())
        {
            return true;
        }

        // Without an edition there is no form behind the list.
        if (!ShowEditions || _edition is null)
        {
            return false;
        }

        CloseEditions();
        return true;
    }

    /// <summary>Stops the running requests.</summary>
    internal void Stop()
    {
        Loading.Cancel();
        Cover.Stop();
        Editions?.Stop();
    }

    private Task ChooseEditionAsync()
    {
        Editions = new EditionsViewModel(_provider, _work!, _edition?.Key ?? "", edition => _ = LoadEditionAsync(edition.Key));
        RaiseLayout();
        return Editions.LoadAsync();
    }

    private Task LoadEditionAsync(string key)
    {
        CloseEditions();
        return Loading.RunAsync(async token =>
        {
            SearchEdition edition = await _provider.PreviewAsync(key, _work!.Authors, token).ConfigureAwait(true);
            return () => UseEdition(edition);
        });
    }

    private void UseEdition(SearchEdition edition)
    {
        _edition = edition;
        Title = string.IsNullOrWhiteSpace(edition.Title) ? _work!.Title : edition.Title;
        Author = edition.Authors;
        PagesText = PageCountText.Write(edition.Pages ?? _work!.Pages);
        Details = new BookMetadataEditor(new BookMetadata(_work!.Key, edition.Key, edition.Publisher, edition.PublicationDate, edition.Isbn,
            edition.Edition, edition.Language, edition.Description, edition.CoverId, ReadOnlyMemory<byte>.Empty), keepCover: false);
        Cover.Use(edition.CoverId);
        Raise(nameof(Details), nameof(EditionLabel), nameof(EditionPublisher), nameof(EditionAccessibleName));
    }

    private void ContinueByHand()
    {
        Stop();
        if (Title.Length == 0)
        {
            Title = _work is null ? "" : new SearchResult(_work).Title;
            Author = _work?.Authors ?? "";
        }

        IsByHand = true;
        Cover.Use(coverId: null);
        _edition = null;
        Details = null;
        Editions = null;
        ShowFields = true;
        Raise(nameof(IsByHand), nameof(Details), nameof(EditionLabel), nameof(EditionPublisher), nameof(EditionAccessibleName));
        RaiseLayout();
    }

    private void CloseEditions()
    {
        Editions?.Stop();
        Editions = null;
        RaiseLayout();
    }

    private void OpenFields()
    {
        ShowFields = true;
        RaiseLayout();
    }

    private void SelectStatus(ReadingStatus status)
    {
        Status = status;
        Raise(nameof(Status), nameof(Statuses));
    }

    private void Save()
    {
        // A second tap can arrive before the screen closes.
        if (_isSaved || Cover.IsBusy || !ShowForm || !IsComplete(out int? pageCount))
        {
            return;
        }

        Cover.Take(cover => Finish(pageCount, cover));
    }

    /// <summary>Adds the book. The cover is decided before the finish question, because that question shows the errors of the date.</summary>
    /// <param name="pageCount">The page count, or null.</param>
    /// <param name="cover">The image to save, or an empty one.</param>
    private void Finish(int? pageCount, ReadOnlyMemory<byte> cover)
    {
        if (Status == ReadingStatus.Finished)
        {
            _reading.AskFinishOfNewBook(date => Add(pageCount, cover, date));
            return;
        }

        _ = Add(pageCount, cover, finishedOn: null);
    }

    /// <summary>Checks the fields before the finish question, so that the question is not asked for nothing.</summary>
    /// <param name="pageCount">The entered page count, or null.</param>
    private bool IsComplete(out int? pageCount)
    {
        bool hasPages = PageCountText.TryRead(PagesText, out pageCount) && ReadingRules.IsPageCount(pageCount);
        string input = "";
        try
        {
            _ = BookText.Require(Title, Author);
        }
        catch (BookInputException exception)
        {
            input = exception.Describe();
            OpenFields();
        }

        SetErrors(input, hasPages ? "" : PageCountText.ERROR, "");
        return hasPages && input.Length == 0;
    }

    private bool Add(int? pageCount, ReadOnlyMemory<byte> cover, ReadingDate? finishedOn)
    {
        try
        {
            Book book = _library.Add(new NewBook(Title, Author)
            {
                Status = Status,
                PageCount = pageCount,
                FinishedOn = finishedOn,
                Metadata = Details is null ? null : Details.ToMetadata() with { Cover = cover },
                ShelfIds = Shelves.SelectedShelfIds,
            });
            _isSaved = true;
            _added(book);
            return true;
        }
        catch (LibraryStoreException exception)
        {
            Trace.TraceError(exception.ToString());
            _reading.CloseSheet();
            SetErrors("", "", "Folium could not save this book. The text is still in the form.");
            return false;
        }
    }

    private void SetText(ref string field, string value, string name)
    {
        field = value ?? "";
        SetErrors("", "", "");
        Raise(name);
    }

    private void SetErrors(string input, string pages, string save)
    {
        InputError = input;
        PagesError = pages;
        SaveError = save;
        Raise(nameof(InputError), nameof(PagesError), nameof(SaveError));
    }

    private void RaiseLayout()
    {
        Raise(nameof(Editions), nameof(ShowEditions), nameof(Heading), nameof(ShowForm), nameof(ShowFields), nameof(ShowSummary), nameof(ShowDetailFields));
    }
}
