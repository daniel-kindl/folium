using System.Globalization;

namespace Folium.ViewModels;

/// <summary>Reads and writes the page count of a text field.</summary>
internal static class PageCountText
{
    /// <summary>The message for a number that no book can have.</summary>
    public const string ERROR = "Enter a number from 1 to 99999.";

    /// <summary>The text of a page count. Empty when it is not known.</summary>
    /// <param name="pageCount">The page count, or null.</param>
    public static string Write(int? pageCount)
    {
        return pageCount?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>True when the text is a number or blank. The library checks the range.</summary>
    /// <param name="text">The text of the field.</param>
    /// <param name="pageCount">The number, or null for blank text.</param>
    public static bool TryRead(string text, out int? pageCount)
    {
        string trimmed = text.Trim();
        bool isNumber = int.TryParse(trimmed, NumberStyles.None, CultureInfo.CurrentCulture, out int pages);
        pageCount = isNumber ? pages : null;
        return isNumber || trimmed.Length == 0;
    }
}
