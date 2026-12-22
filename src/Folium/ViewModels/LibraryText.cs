using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The words that the library screen builds from its state.</summary>
internal static class LibraryText
{
    private static readonly HashSet<string> SortModes = new(StringComparer.Ordinal)
    {
        "title-asc",
        "title-desc",
        "author-asc",
        "author-desc",
    };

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

    internal static string Count(int count, string query, bool hasStatus, bool hasShelf)
    {
        List<string> filters = FilterNames(BookText.FoldForSearch(query.Trim()).Length > 0, hasStatus, hasShelf);
        return filters.Count == 0
            ? CountNoun(count)
            : $"{CountNoun(count)} {(count == 1 ? "matches" : "match")} {JoinFilters(filters)}";
    }

    internal static string NoMatch(string query, bool hasStatus, bool hasShelf)
    {
        bool hasQuery = BookText.FoldForSearch(query.Trim()).Length > 0;
        return hasQuery
            ? $"No books match {JoinFilters(FilterNames(hasQuery, hasStatus, hasShelf))}."
            : NoQueryMatchText(hasStatus, hasShelf);
    }

    private static string NoQueryMatchText(bool hasStatus, bool hasShelf)
    {
        return (hasStatus, hasShelf) switch
        {
            (true, false) => "No books with this status.",
            (false, true) => "No books on this shelf.",
            (true, true) => "No books match status and shelf.",
            _ => "No books match the current filters.",
        };
    }

    private static List<string> FilterNames(bool hasQuery, bool hasStatus, bool hasShelf)
    {
        List<string> filters = [];
        if (hasQuery)
        {
            filters.Add("your search");
        }

        if (hasStatus)
        {
            filters.Add("status");
        }

        if (hasShelf)
        {
            filters.Add("shelf");
        }

        return filters;
    }

    private static string JoinFilters(List<string> filters)
    {
        return filters.Count switch
        {
            1 => filters[0],
            2 => $"{filters[0]} and {filters[1]}",
            _ => $"{filters[0]}, {filters[1]}, and {filters[2]}",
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
