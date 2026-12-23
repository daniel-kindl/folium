using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The message after a save and the message with Undo.</summary>
public partial class MessageBar : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public MessageBar()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
