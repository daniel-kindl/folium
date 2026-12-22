namespace Folium.ViewModels;

/// <summary>One shelf in the list that renames and deletes shelves.</summary>
/// <param name="Id">The shelf identifier.</param>
/// <param name="Name">The shelf name.</param>
/// <param name="CountText">The number of books on the shelf.</param>
public sealed record ShelfRow(Guid Id, string Name, string CountText);
