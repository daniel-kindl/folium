using Folium.Books;

namespace Folium;

/// <summary>Filters, searches, and sorts saved books for the library screen.</summary>
internal static class LibraryQuery
{
    private static readonly HashSet<string> SortModes =
    [
        with(StringComparer.Ordinal),
        "title-asc",
        "title-desc",
        "author-asc",
        "author-desc",
    ];

    public static IReadOnlyList<Book> Apply(
        IReadOnlyList<Book> books,
        ReadingStatus? status,
        Guid? shelfId,
        string query,
        string sort)
    {
        if (!SortModes.Contains(sort))
        {
            throw new ArgumentOutOfRangeException(nameof(sort), "The library sort value is not valid.");
        }

        string[] words = BookText.FoldForSearch(query).Split(separator: null as char[], StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<Book> matching = books.Where(book => Matches(book, status, shelfId, words));
        return SortBooks(matching, sort);
    }

    private static IReadOnlyList<Book> SortBooks(IEnumerable<Book> matching, string sort)
    {
        bool byTitle = sort.StartsWith("title", StringComparison.Ordinal);
        bool descending = sort.EndsWith("desc", StringComparison.Ordinal);
        IOrderedEnumerable<Book> sorted = descending
            ? matching.OrderByDescending(book => BookText.FoldForSearch(SortText(book, byTitle)), StringComparer.OrdinalIgnoreCase)
                .ThenBy(book => SortText(book, byTitle), StringComparer.Ordinal)
                .ThenBy(book => book.Id)
            : matching.OrderBy(book => BookText.FoldForSearch(SortText(book, byTitle)), StringComparer.OrdinalIgnoreCase)
                .ThenBy(book => SortText(book, byTitle), StringComparer.Ordinal)
                .ThenBy(book => book.Id);

        return [.. sorted];
    }

    private static bool Matches(Book book, ReadingStatus? status, Guid? shelfId, string[] words)
    {
        return MatchesStatus(book, status) && MatchesShelf(book, shelfId) && MatchesWords(book, words);
    }

    private static bool MatchesStatus(Book book, ReadingStatus? status)
    {
        return status is null || book.Status == status;
    }

    private static bool MatchesShelf(Book book, Guid? shelfId)
    {
        return shelfId is null || book.ShelfIds.Contains(shelfId.Value);
    }

    private static bool MatchesWords(Book book, string[] words)
    {
        return Array.TrueForAll(words, word => Contains(book.Title, word) || Contains(book.Author, word));
    }

    private static string SortText(Book book, bool byTitle)
    {
        return byTitle ? book.Title : book.Author;
    }

    private static bool Contains(string value, string word)
    {
        return BookText.FoldForSearch(value).Contains(word, StringComparison.OrdinalIgnoreCase);
    }
}
