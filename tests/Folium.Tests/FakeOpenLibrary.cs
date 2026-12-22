using System.Globalization;
using Folium.Search;

namespace Folium.Tests;

/// <summary>An Open Library with one book, that records the requests and can fail or wait.</summary>
internal sealed class FakeOpenLibrary : IBookSearch
{
    public static readonly SearchEdition English = new("/books/OL1M", "Dune", "Frank Herbert", "Ace", "1990", "9780441172719", "Paperback", "eng", "A desert planet.", CoverId: 42, Pages: 604);

    public static readonly SearchEdition Czech = new("/books/OL2M", "Duna", "Frank Herbert", "Baronet", "2006", "", "", "cze", "", CoverId: null);

    /// <summary>The works on every result page.</summary>
    public SearchWork[] Works { get; set; } = [new("/works/OL1W", "Dune", "Frank Herbert", "1965", Pages: 592, Suggested: English)];

    /// <summary>The editions on every edition page.</summary>
    public SearchEdition[] Editions { get; set; } = [English, Czech];

    public bool HasAnotherPage { get; set; }

    /// <summary>The failure of the next requests. Null answers them.</summary>
    public SearchException? Failure { get; set; }

    /// <summary>Holds the next requests until it is completed.</summary>
    public TaskCompletionSource? Gate { get; set; }

    /// <summary>The requests in their order.</summary>
    public List<string> Requests { get; } = [];

    public async Task<SearchPage<SearchWork>> SearchAsync(string text, int page, CancellationToken cancellationToken)
    {
        await AnswerAsync(string.Create(CultureInfo.InvariantCulture, $"search {text} {page}"), cancellationToken).ConfigureAwait(true);
        return new SearchPage<SearchWork>(Works, HasAnotherPage);
    }

    public async Task<SearchPage<SearchEdition>> EditionsAsync(string workKey, int page, CancellationToken cancellationToken)
    {
        await AnswerAsync(string.Create(CultureInfo.InvariantCulture, $"editions {workKey} {page}"), cancellationToken).ConfigureAwait(true);
        return new SearchPage<SearchEdition>(Editions, HasAnotherPage);
    }

    public async Task<SearchEdition> PreviewAsync(string editionKey, string knownAuthors, CancellationToken cancellationToken)
    {
        await AnswerAsync($"edition {editionKey}", cancellationToken).ConfigureAwait(true);
        return Editions.Single(edition => string.Equals(edition.Key, editionKey, StringComparison.Ordinal));
    }

    public Task<byte[]?> CoverAsync(int coverId, CancellationToken cancellationToken)
    {
        Requests.Add(string.Create(CultureInfo.InvariantCulture, $"cover {coverId}"));
        return Task.FromResult<byte[]?>([1, 2, 3]);
    }

    private async Task AnswerAsync(string request, CancellationToken cancellationToken)
    {
        Requests.Add(request);
        if (Gate is not null)
        {
            await Gate.Task.WaitAsync(cancellationToken).ConfigureAwait(true);
        }

        if (Failure is not null)
        {
            throw Failure;
        }
    }
}
