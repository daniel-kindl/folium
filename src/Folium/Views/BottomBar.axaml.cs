using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The tabs and the way to find or add a book.</summary>
public partial class BottomBar : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public BottomBar()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
