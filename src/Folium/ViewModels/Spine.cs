using Folium.Books;

namespace Folium.ViewModels;

/// <summary>Chooses the colour and the width of a book spine.</summary>
internal static class Spine
{
    private const double FULL_WIDTH = 100;
    private const double SMALLEST_WIDTH = 74;
    private const double UNKNOWN_WIDTH = 85;
    private const int SHORT_BOOK = 100;
    private const int LONG_BOOK = 800;
    private const double LARGE_TEXT = 1.5;

    /// <summary>The order is part of the saved look: a book gets its colour from a position in this list.</summary>
    private static readonly string[] Colours = ["red", "green", "blue", "plum", "ochre", "rust", "slate"];

    /// <summary>Returns the colour name. It depends only on the identifier, so an edit or a restore keeps it.</summary>
    /// <param name="bookId">The saved book identifier.</param>
    public static string Colour(Guid bookId)
    {
        int hash = 0;
        foreach (byte unit in bookId.ToByteArray())
        {
            hash = unchecked((hash * 31) + unit);
        }

        return Colours[(hash & int.MaxValue) % Colours.Length];
    }

    /// <summary>Returns the width as a percentage of the row.</summary>
    /// <param name="pageCount">The page count. Null means that it is not known.</param>
    /// <param name="status">The reading status.</param>
    /// <param name="textScale">The text scale of the phone. The normal scale is 1.</param>
    public static double WidthPercent(int? pageCount, ReadingStatus status, double textScale)
    {
        return status == ReadingStatus.Reading || textScale >= LARGE_TEXT
            ? FULL_WIDTH
            : WidthFor(pageCount);
    }

    private static double WidthFor(int? pageCount)
    {
        return pageCount is int pages
            ? SMALLEST_WIDTH + ((Math.Clamp(pages, SHORT_BOOK, LONG_BOOK) - SHORT_BOOK) * (FULL_WIDTH - SMALLEST_WIDTH) / (LONG_BOOK - SHORT_BOOK))
            : UNKNOWN_WIDTH;
    }
}
