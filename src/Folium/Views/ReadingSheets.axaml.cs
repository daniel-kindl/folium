using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The questions about a date, the page and the page count.</summary>
public partial class ReadingSheets : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public ReadingSheets()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
