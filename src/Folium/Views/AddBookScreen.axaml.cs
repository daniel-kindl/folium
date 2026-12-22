using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The book that is being added, and its editions.</summary>
public partial class AddBookScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public AddBookScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
