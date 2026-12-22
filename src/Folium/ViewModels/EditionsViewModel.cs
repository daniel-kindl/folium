using System.Windows.Input;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>The editions of one work, with a language filter over the editions loaded so far.</summary>
public sealed class EditionsViewModel : ObservableModel
{
    private const string ALL = "All";

    private readonly IBookSearch _provider;
    private readonly OnlineCovers _covers;
    private readonly SearchWork _work;
    private readonly string _currentKey;
    private readonly List<EditionChoice> _loaded = [];
    private string _language = ALL;
    private int _page;
    private bool _hasAnotherPage;

    internal EditionsViewModel(IBookSearch provider, SearchWork work, string currentKey, Action<SearchEdition> choose)
    {
        _provider = provider;
        _covers = new OnlineCovers(provider);
        _work = work;
        _currentKey = currentKey;
        ChooseCommand = new RelayCommand(edition => choose((SearchEdition)edition!), edition => edition is SearchEdition);
        Online.PropertyChanged += (_, _) => Raise(nameof(CanShowMore), nameof(HasNone));
    }

    /// <summary>Uses an edition. The parameter is a <see cref="SearchEdition"/>.</summary>
    public ICommand ChooseCommand { get; }

    /// <summary>Shows one language. The parameter is its name.</summary>
    public ICommand FilterCommand => field ??= new RelayCommand(name => Filter((string)name!), name => name is string);

    /// <summary>Adds the next page to the list.</summary>
    public ICommand ShowMoreCommand => field ??= new RelayCommand(_ => _ = ShowMoreAsync(), _ => true);

    /// <summary>Runs the failed request again.</summary>
    public ICommand RetryCommand => field ??= new RelayCommand(_ => _ = Online.RetryAsync(), _ => true);

    /// <summary>The Open Library request.</summary>
    public OnlineLoad Online { get; } = new();

    /// <summary>The editions in the selected language.</summary>
    public IReadOnlyList<EditionChoice> Shown { get; private set; } = [];

    /// <summary>The languages of the loaded editions, after All.</summary>
    public IReadOnlyList<LanguageChoice> Languages { get; private set; } = [];

    /// <summary>True when there is more than one language to choose from.</summary>
    public bool HasLanguages => Languages.Count > 2;

    /// <summary>True when the work has no edition.</summary>
    public bool HasNone => _page > 0 && _loaded.Count == 0 && !_hasAnotherPage;

    /// <summary>True when the next page can be loaded.</summary>
    public bool CanShowMore => _hasAnotherPage && !Online.IsBusy && !Online.HasFailed;

    /// <summary>Loads the first page.</summary>
    internal Task LoadAsync()
    {
        return LoadAsync(1);
    }

    /// <summary>Adds the next page under the current editions.</summary>
    public Task ShowMoreAsync()
    {
        return CanShowMore ? LoadAsync(_page + 1) : Task.CompletedTask;
    }

    /// <summary>Stops the running requests.</summary>
    internal void Stop()
    {
        Online.Cancel();
        _covers.Stop();
    }

    private void Filter(string language)
    {
        _language = language;
        Show();
    }

    private Task LoadAsync(int page)
    {
        return Online.RunAsync(async token =>
        {
            SearchPage<SearchEdition> found = await _provider.EditionsAsync(_work.Key, page, token).ConfigureAwait(true);
            return () => Add(found, page);
        });
    }

    private void Add(SearchPage<SearchEdition> found, int page)
    {
        _page = page;
        _hasAnotherPage = found.HasAnotherPage;
        _loaded.AddRange(found.Items.Select(edition => new EditionChoice(edition, string.Equals(edition.Key, _currentKey, StringComparison.Ordinal), _covers.Add(edition.CoverId))));
        Show();
    }

    private void Show()
    {
        Shown = [.. _loaded.Where(edition => IsAll(_language) || edition.Languages.Contains(_language, StringComparer.Ordinal))];
        IEnumerable<string> names = _loaded.SelectMany(edition => edition.Languages).GroupBy(name => name, StringComparer.Ordinal)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.Ordinal).Select(group => group.Key);
        Languages = [.. names.Prepend(ALL).Select(name => new LanguageChoice(name, string.Equals(name, _language, StringComparison.Ordinal)))];
        Raise(nameof(Shown), nameof(Languages), nameof(HasLanguages));
    }

    private static bool IsAll(string language)
    {
        return string.Equals(language, ALL, StringComparison.Ordinal);
    }
}
