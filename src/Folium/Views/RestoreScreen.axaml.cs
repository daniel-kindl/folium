using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question whether a backup replaces the library.</summary>
public partial class RestoreScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public RestoreScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
