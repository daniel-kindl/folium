using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question whether covers are kept on the device.</summary>
public partial class CoverQuestion : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public CoverQuestion()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
