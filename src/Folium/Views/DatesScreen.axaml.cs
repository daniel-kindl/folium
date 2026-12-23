using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The finished books without a date, with the choices for each.</summary>
public partial class DatesScreen : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public DatesScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
