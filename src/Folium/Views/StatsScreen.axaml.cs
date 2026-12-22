using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The number of books that were finished this year.</summary>
public partial class StatsScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public StatsScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
