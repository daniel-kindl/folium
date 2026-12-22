namespace Folium.ViewModels;

/// <summary>The two parts of the library screen.</summary>
/// <param name="Reading">The books that the person is reading. Empty when a filter is active.</param>
/// <param name="Others">All other shown books. With a filter, every match.</param>
public sealed record LibrarySections(IReadOnlyList<BookRow> Reading, IReadOnlyList<BookRow> Others)
{
    /// <summary>True when the screen starts with the books that the person is reading.</summary>
    public bool ShowReading => Reading.Count > 0;

    internal static LibrarySections Create(IReadOnlyList<BookRow> rows, bool isFiltered)
    {
        return isFiltered
            ? new([], rows)
            : new([.. rows.Where(row => row.IsReading)], [.. rows.Where(row => !row.IsReading)]);
    }
}
