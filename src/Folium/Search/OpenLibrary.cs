using System.Collections.Concurrent;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Folium.Search;

/// <summary>A paced Open Library client with a bounded session cache. The caller owns the HTTP client.</summary>
/// <param name="http">The HTTP client used for provider requests.</param>
/// <param name="time">The clock that spaces the requests. Null uses the system clock.</param>
/// <param name="language">Gives the phone's language for each search. Null uses the current UI culture.</param>
public sealed class OpenLibrary(HttpClient http, TimeProvider? time = null, Func<CultureInfo>? language = null) : IBookSearch, IDisposable
{
    private const int PAGE_SIZE = 20;
    private const int METADATA_CACHE_LIMIT = 64;

    private const string SEARCH_FIELDS = "key,title,author_name,first_publish_year,cover_i,number_of_pages_median,"
        + "editions,editions.key,editions.title,editions.language,editions.cover_i,editions.publisher,editions.publish_date";

    private readonly TimeProvider _time = time ?? TimeProvider.System;
    private readonly RequestQueue _queue = new(time ?? TimeProvider.System);
    private readonly ConcurrentDictionary<string, byte[]> _cache = new(StringComparer.Ordinal);

    /// <summary>Releases the request queue. Call only after pending requests finish.</summary>
    public void Dispose()
    {
        _queue.Dispose();
    }

    /// <inheritdoc />
    public async Task<SearchPage<SearchWork>> SearchAsync(string text, int page, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        string url = "https://openlibrary.org/search.json?q=" + Uri.EscapeDataString(text.Trim())
            + "&lang=" + Language() + "&fields=" + SEARCH_FIELDS + "&limit=" + PAGE_SIZE.ToString(CultureInfo.InvariantCulture)
            + "&page=" + page.ToString(CultureInfo.InvariantCulture);
        using JsonDocument document = await ReadJsonAsync(url, cancellationToken).ConfigureAwait(false);
        return Page(document.RootElement, "docs", OpenLibraryJson.Works(document.RootElement));
    }

    /// <inheritdoc />
    public async Task<SearchPage<SearchEdition>> EditionsAsync(string workKey, int page, CancellationToken cancellationToken)
    {
        RequireKey(workKey, "works", 'W');
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        int offset = (page - 1) * PAGE_SIZE;
        string url = "https://openlibrary.org" + workKey + "/editions.json?limit=" + PAGE_SIZE.ToString(CultureInfo.InvariantCulture)
            + "&offset=" + offset.ToString(CultureInfo.InvariantCulture);
        using JsonDocument document = await ReadJsonAsync(url, cancellationToken).ConfigureAwait(false);
        try
        {
            JsonElement root = document.RootElement;
            OpenLibraryJson.RequireArray(root, "entries");
            SearchEdition[] editions = [.. OpenLibraryJson.Array(root, "entries")
                .Where(item => OpenLibraryJson.ValidKey(OpenLibraryJson.Text(item, "key"), "books", 'M'))
                .Select(OpenLibraryJson.Edition)];
            return Page(root, "entries", editions);
        }
        catch (JsonException exception)
        {
            throw InvalidResponse(exception);
        }
    }

    /// <inheritdoc />
    public async Task<SearchEdition> PreviewAsync(string editionKey, string knownAuthors, CancellationToken cancellationToken)
    {
        RequireKey(editionKey, "books", 'M');
        using JsonDocument document = await ReadJsonAsync("https://openlibrary.org" + editionKey + ".json", cancellationToken).ConfigureAwait(false);
        SearchEdition edition = OpenLibraryJson.Edition(document.RootElement);
        return edition with
        {
            Authors = string.IsNullOrWhiteSpace(knownAuthors)
                ? await ReadAuthorsAsync(document.RootElement, cancellationToken).ConfigureAwait(false)
                : knownAuthors,
        };
    }

    private async Task<string> ReadAuthorsAsync(JsonElement edition, CancellationToken cancellationToken)
    {
        List<string> authors = [];
        foreach (JsonElement author in OpenLibraryJson.Array(edition, "authors"))
        {
            string key = OpenLibraryJson.Text(author, "key");
            if (!OpenLibraryJson.ValidKey(key, "authors", 'A'))
            {
                continue;
            }

            string? name = await ReadAuthorNameAsync(key, cancellationToken).ConfigureAwait(false);
            if (name is not null)
            {
                authors.Add(name);
            }
        }

        return string.Join(", ", authors);
    }

    /// <inheritdoc />
    public Task<byte[]?> CoverAsync(int coverId, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(coverId);
        return ReadAsync("https://covers.openlibrary.org/b/id/" + coverId.ToString(CultureInfo.InvariantCulture) + "-M.jpg?default=false", cancellationToken);
    }

    /// <summary>The provider knows two-letter codes only. The invariant culture and a language such as Filipino have none.</summary>
    private string Language()
    {
        string code = (language?.Invoke() ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName;
        return code.Length == 2 && !string.Equals(code, "iv", StringComparison.Ordinal) ? code : "en";
    }

    private async Task<JsonDocument> ReadJsonAsync(string url, CancellationToken cancellationToken)
    {
        byte[]? bytes = await ReadAsync(url, cancellationToken).ConfigureAwait(false);
        try
        {
            return JsonDocument.Parse(bytes ?? throw new JsonException("The provider record does not exist."));
        }
        catch (JsonException exception)
        {
            throw InvalidResponse(exception);
        }
    }

    private async Task<byte[]?> ReadAsync(string url, CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(url, out byte[]? loaded))
        {
            return loaded;
        }

        bool isCover = url.StartsWith("https://covers.", StringComparison.Ordinal);
        await _queue.EnterAsync(isCover, cancellationToken).ConfigureAwait(false);
        try
        {
            // The request before this one can have been for the same address.
            return _cache.TryGetValue(url, out byte[]? cached)
                ? cached
                : await SendAsync(url, isCover, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsConnectionError(exception))
        {
            throw new SearchException("Could not reach Open Library. Check your connection and try again.", exception) { IsOffline = !IsRefused(exception) };
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SearchException("Open Library took too long to respond. Try again.", exception);
        }
        finally
        {
            _queue.Leave();
        }
    }

    /// <summary>True for an error of the connection. Android gives a WebException when an open connection drops.</summary>
    /// <param name="exception">The error of the request.</param>
    private static bool IsConnectionError(Exception exception)
    {
        return exception is HttpRequestException or WebException or IOException;
    }

    /// <summary>True when the provider answered with an error status, so the phone is not offline.</summary>
    /// <param name="exception">The error of the request.</param>
    private static bool IsRefused(Exception exception)
    {
        return exception is HttpRequestException { StatusCode: not null };
    }

    private async Task<byte[]?> SendAsync(string url, bool isCover, CancellationToken cancellationToken)
    {
        // A canceled request sends nothing, so it must not hold up the next one.
        cancellationToken.ThrowIfCancellationRequested();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        using HttpRequestMessage request = new(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("Folium/1.0 (+https://github.com/daniel-kindl/folium)");
        _queue.HoldUntil(_time.GetUtcNow().AddSeconds(1));
        using HttpResponseMessage response = await http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        ApplyStatus(response);
        if (response.StatusCode == HttpStatusCode.NotFound && isCover)
        {
            return null;
        }

        _ = response.EnsureSuccessStatusCode();
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(timeout.Token).ConfigureAwait(false);
        CacheResponse(url, bytes);
        return bytes;
    }

    private void CacheResponse(string url, byte[] bytes)
    {
        if (url.StartsWith("https://openlibrary.org/", StringComparison.Ordinal))
        {
            ValidateMetadata(url, bytes);
        }

        if (_cache.Count >= METADATA_CACHE_LIMIT)
        {
            _cache.Clear();
        }

        _cache[url] = bytes;
    }

    private static void ValidateMetadata(string url, byte[] bytes)
    {
        try
        {
            using JsonDocument document = JsonDocument.Parse(bytes);
            JsonElement root = document.RootElement;
            if (url.Contains("/search.json?", StringComparison.Ordinal))
            {
                _ = OpenLibraryJson.Works(root);
            }
            else if (url.Contains("/editions.json?", StringComparison.Ordinal))
            {
                OpenLibraryJson.RequireArray(root, "entries");
                foreach (JsonElement entry in OpenLibraryJson.Array(root, "entries"))
                {
                    _ = OpenLibraryJson.Edition(entry);
                }
            }
            else if (url.Contains("/books/", StringComparison.Ordinal))
            {
                _ = OpenLibraryJson.Edition(root);
                foreach (JsonElement author in OpenLibraryJson.Array(root, "authors"))
                {
                    _ = OpenLibraryJson.Text(author, "key");
                }
            }
            else
            {
                _ = OpenLibraryJson.Text(root, "name");
            }
        }
        catch (JsonException exception)
        {
            throw InvalidResponse(exception);
        }
    }

    private void ApplyStatus(HttpResponseMessage response)
    {
        if (response.Headers.RetryAfter is { } retry)
        {
            _queue.HoldUntil(retry.Date ?? _time.GetUtcNow().Add(retry.Delta ?? TimeSpan.FromSeconds(1)));
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            throw new SearchException("Open Library is receiving too many requests. Wait before trying again.");
        }

        if (response.StatusCode >= HttpStatusCode.InternalServerError)
        {
            throw new SearchException("Open Library is unavailable. Try again later.");
        }
    }

    private static SearchPage<T> Page<T>(JsonElement root, string arrayName, IReadOnlyList<T> items)
    {
        int received = OpenLibraryJson.Array(root, arrayName).Count();
        return new SearchPage<T>(items, received == PAGE_SIZE);
    }

    private async Task<string?> ReadAuthorNameAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            using JsonDocument person = await ReadJsonAsync("https://openlibrary.org" + key + ".json", cancellationToken).ConfigureAwait(false);
            return OpenLibraryJson.Text(person.RootElement, "name");
        }
        catch (SearchException)
        {
            return null;
        }
    }

    private static void RequireKey(string key, string kind, char suffix)
    {
        if (!OpenLibraryJson.ValidKey(key, kind, suffix))
        {
            throw new ArgumentException("The provider identifier is invalid.", nameof(key));
        }
    }

    private static SearchException InvalidResponse(JsonException exception)
    {
        return new SearchException("Open Library sent an unreadable response. Try again.", exception);
    }
}
