using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question for the name of a shelf.</summary>
public partial class ShelfNameQuestion : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public ShelfNameQuestion()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
