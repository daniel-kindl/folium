using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The two parts of the library screen.</summary>
/// <param name="Reading">The books that the person is reading. Empty when a filter is active.</param>
/// <param name="Others">All other shown books. With a filter, every match.</param>
public sealed record LibrarySections(IReadOnlyList<BookRow> Reading, IReadOnlyList<BookRow> Others)
{
    /// <summary>True when the screen starts with the books that the person is reading.</summary>
    public bool ShowReading => Reading.Count > 0;

    /// <summary>The book that the person started last. Empty when the person reads no book.</summary>
    public IReadOnlyList<BookRow> Current { get; } = [.. Reading.OrderByDescending(Started).Take(1)];

    /// <summary>The other books that the person is reading, in the sort order.</summary>
    public IReadOnlyList<BookRow> AlsoReading => [.. Reading.Except(Current)];

    /// <summary>True when the person is reading more than one book.</summary>
    public bool ShowAlsoReading => Reading.Count > 1;

    /// <summary>The spines without books that a new library shows.</summary>
    public static IReadOnlyList<BookRow> EmptyStack { get; } =
    [
        Blank("green"),
        Blank("rust"),
        Blank("blue"),
        Blank("ochre"),
    ];

    /// <summary>The heading at the top of the library screen.</summary>
    public string Heading => ShowReading ? "Reading" : "Library";

    internal static LibrarySections Create(IReadOnlyList<BookRow> rows, bool isFiltered)
    {
        return isFiltered
            ? new([], rows)
            : new([.. rows.Where(row => row.IsReading)], [.. rows.Where(row => !row.IsReading)]);
    }

    private static DateOnly Started(BookRow row)
    {
        return row.StartedOn is ReadingDate date ? date.Day ?? new DateOnly(date.Year, 1, 1) : DateOnly.MinValue;
    }

    private static BookRow Blank(string colour)
    {
        return new(Guid.Empty, "", "", "") { Colour = colour };
    }
}
