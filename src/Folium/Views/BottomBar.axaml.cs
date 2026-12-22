using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The tabs and the way to find or add a book.</summary>
public partial class BottomBar : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public BottomBar()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
