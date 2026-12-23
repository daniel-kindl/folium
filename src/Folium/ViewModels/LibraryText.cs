using System.Globalization;

namespace Folium.ViewModels;

/// <summary>The words that the library screen builds from its state.</summary>
internal static class LibraryText
{
    private static readonly HashSet<string> SortModes =
    [
        with(StringComparer.Ordinal),
        "title-asc",
        "title-desc",
        "author-asc",
        "author-desc",
    ];

    internal static bool IsSort(string sort)
    {
        return SortModes.Contains(sort);
    }

    internal static string SortLabel(string sort)
    {
        return sort switch
        {
            "title-asc" => "Title A–Z",
            "title-desc" => "Title Z–A",
            "author-asc" => "Author A–Z",
            "author-desc" => "Author Z–A",
            _ => throw new InvalidOperationException("The library sort value is not valid."),
        };
    }

    internal static string Count(int count, bool hasStatus, bool hasShelf)
    {
        string filters = (hasStatus, hasShelf) switch
        {
            (true, false) => "status",
            (false, true) => "shelf",
            (true, true) => "status and shelf",
            _ => "",
        };
        return filters.Length == 0 ? CountNoun(count) : $"{CountNoun(count)} {(count == 1 ? "matches" : "match")} {filters}";
    }

    internal static string NoMatch(bool hasStatus, bool hasShelf)
    {
        return (hasStatus, hasShelf) switch
        {
            (true, false) => "No books with this status.",
            (false, true) => "No books on this shelf.",
            (true, true) => "No books match status and shelf.",
            _ => "No books match the current filters.",
        };
    }

    internal static string CountNoun(int count)
    {
        return $"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? "book" : "books")}";
    }

    internal static string ShelfCountNoun(int count)
    {
        return $"{count.ToString(CultureInfo.InvariantCulture)} {(count == 1 ? "shelf" : "shelves")}";
    }
}
