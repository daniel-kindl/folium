using System.Globalization;

namespace Folium.ViewModels;

/// <summary>One year that the stats can show.</summary>
/// <param name="Year">The calendar year.</param>
/// <param name="IsSelected">True for the shown year.</param>
public sealed record YearChoice(int Year, bool IsSelected)
{
    /// <summary>The year as text.</summary>
    public string Text => Year.ToString(CultureInfo.InvariantCulture);
}
