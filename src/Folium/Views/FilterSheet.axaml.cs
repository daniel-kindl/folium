using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The one place for status, shelf and sort.</summary>
public partial class FilterSheet : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public FilterSheet()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
