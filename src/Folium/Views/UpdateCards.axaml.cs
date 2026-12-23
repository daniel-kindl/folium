using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The available update, its download and its errors.</summary>
public partial class UpdateCards : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public UpdateCards()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
