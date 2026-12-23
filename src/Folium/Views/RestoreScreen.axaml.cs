using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question whether a backup replaces the library.</summary>
public partial class RestoreScreen : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public RestoreScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
