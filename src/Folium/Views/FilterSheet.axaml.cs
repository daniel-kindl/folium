using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The one place for status, shelf and sort.</summary>
public partial class FilterSheet : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public FilterSheet()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
