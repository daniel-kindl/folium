namespace Folium.ViewModels;

/// <summary>Chooses the colour of a book spine.</summary>
internal static class Spine
{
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
}
