using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The shelves, to add, rename or delete one.</summary>
public partial class ShelvesScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public ShelvesScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
