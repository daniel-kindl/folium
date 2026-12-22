using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The message after a save and the message with Undo.</summary>
public partial class MessageBar : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public MessageBar()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
