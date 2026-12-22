namespace Folium.ViewModels;

/// <summary>One month of the chart.</summary>
/// <param name="Letter">The first letter of the month.</param>
/// <param name="Books">The books that were finished in the month.</param>
/// <param name="Highest">The number of books in the busiest month of the year.</param>
public sealed record MonthColumn(string Letter, IReadOnlyList<BookRow> Books, int Highest);
