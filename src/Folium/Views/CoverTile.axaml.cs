using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>An Open Library cover, or a placeholder while there is none.</summary>
public partial class CoverTile : UserControl
{
    private OnlineCover? _onScreen;

    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public CoverTile()
    {
        AvaloniaXamlLoader.Load(this);
        EffectiveViewportChanged += ViewportChanged;
    }

    /// <summary>True when the cover loads only while the tile is on the screen.</summary>
    public bool LoadsOnScreen { get; set; }

    /// <summary>Stops a waiting cover when its row is removed.</summary>
    /// <param name="e">The visual tree event.</param>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Follow(cover: null);
        base.OnDetachedFromVisualTree(e);
    }

    private void ViewportChanged(object? sender, EffectiveViewportChangedEventArgs e)
    {
        bool isOnScreen = LoadsOnScreen && e.EffectiveViewport.Intersects(new Rect(Bounds.Size));
        Follow(isOnScreen ? DataContext as OnlineCover : null);
    }

    private void Follow(OnlineCover? cover)
    {
        if (ReferenceEquals(_onScreen, cover))
        {
            return;
        }

        _onScreen?.IsOnScreen = false;
        _onScreen = cover;
        cover?.IsOnScreen = true;
    }
}
