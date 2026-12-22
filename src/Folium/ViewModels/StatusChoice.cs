using Folium.Books;

namespace Folium.ViewModels;

/// <summary>One reading status of the Add book screen.</summary>
/// <param name="Status">The reading status.</param>
/// <param name="IsSelected">True when the new book gets this status.</param>
public sealed record StatusChoice(ReadingStatus Status, bool IsSelected)
{
    /// <summary>The words on the button.</summary>
    public string Name => ReadingStatusText.Label(Status);
}
