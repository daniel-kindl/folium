using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question whether covers are kept on the device.</summary>
public partial class CoverQuestion : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public CoverQuestion()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
