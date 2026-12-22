namespace Folium.ViewModels;

/// <summary>The two parts of the library screen.</summary>
/// <param name="Reading">The books that the person is reading. Empty when a filter is active.</param>
/// <param name="Others">All other shown books. With a filter, every match.</param>
public sealed record LibrarySections(IReadOnlyList<BookRow> Reading, IReadOnlyList<BookRow> Others)
{
    /// <summary>True when the screen starts with the books that the person is reading.</summary>
    public bool ShowReading => Reading.Count > 0;

    /// <summary>The spines without books that a new library shows.</summary>
    public static IReadOnlyList<BookRow> EmptyStack { get; } =
    [
        Blank("green", 550),
        Blank("rust", 800),
        Blank("blue", 380),
        Blank("ochre", 680),
    ];

    /// <summary>The heading at the top of the library screen.</summary>
    public string Heading => ShowReading ? "Reading" : "Library";

    internal static LibrarySections Create(IReadOnlyList<BookRow> rows, bool isFiltered)
    {
        return isFiltered
            ? new([], rows)
            : new([.. rows.Where(row => row.IsReading)], [.. rows.Where(row => !row.IsReading)]);
    }

    private static BookRow Blank(string colour, int pageCount)
    {
        return new(Guid.Empty, "", "", "") { Colour = colour, PageCount = pageCount };
    }
}
