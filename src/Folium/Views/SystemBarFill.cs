using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Media;

namespace Folium.Views;

/// <summary>Continues the color of a bar at the bottom of the screen behind the navigation buttons of Android.</summary>
public sealed class SystemBarFill : Border
{
    private IInsetsManager? _insets;

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Border);

    /// <summary>Fills the space below the bar.</summary>
    /// <param name="height">The height of the system bar.</param>
    internal void Fill(double height)
    {
        Height = height;
        Margin = new Thickness(0, 0, 0, -height);
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        _insets = topLevel?.InsetsManager;
        if (_insets is null)
        {
            Fill(height: 0);
            return;
        }

        // Android 15 always draws the app behind its bars. Older versions do it only on request.
        _insets.DisplayEdgeToEdgePreference = true;
        if (_insets.DisplaysEdgeToEdge && topLevel is not null)
        {
            // The theme of the window sets an opaque color again on each change between light and dark. A local value wins over it.
            TopLevel.SetSystemBarColor(topLevel, new SolidColorBrush(Colors.Transparent));
        }

        _insets.SafeAreaChanged += SafeAreaChanged;
        Fill(_insets.SafeAreaPadding.Bottom);
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _insets?.SafeAreaChanged -= SafeAreaChanged;
        _insets = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void SafeAreaChanged(object? sender, SafeAreaChangedArgs e)
    {
        Fill(e.SafeAreaPadding.Bottom);
    }
}
