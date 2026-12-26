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
        string? isbn = Isbn.Read(query);
        IEnumerable<Book> matching = books.Where(book => MatchesFilter(book, status, shelfId) && (MatchesWords(book, words) || MatchesIsbn(book, isbn)));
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

    private static bool MatchesFilter(Book book, ReadingStatus? status, Guid? shelfId)
    {
        return MatchesStatus(book, status) && MatchesShelf(book, shelfId);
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

    private static bool MatchesIsbn(Book book, string? isbn)
    {
        return isbn is not null && book.Metadata is BookMetadata metadata && Isbn.ReadAll(metadata.Isbn).Contains(isbn, StringComparer.Ordinal);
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
