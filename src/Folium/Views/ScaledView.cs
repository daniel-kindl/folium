using Avalonia;
using Avalonia.Controls;

namespace Folium.Views;

/// <summary>A view with the pseudo-class :large at a text scale of 150% or more, so its styles can change the layout.</summary>
public partial class ScaledView : UserControl
{
    private const double LARGE_BODY_SIZE = 24;

    /// <summary>Starts to follow the text size.</summary>
    public ScaledView()
    {
        _ = Bind(BodySizeProperty, this.GetResourceObservable("FoliumBodyFontSize"));
    }

    /// <summary>The size of the body text on this screen.</summary>
    [GeneratedStyledProperty]
    private partial double BodySize { get; set; }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(UserControl);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == BodySizeProperty)
        {
            PseudoClasses.Set(":large", BodySize >= LARGE_BODY_SIZE);
        }
    }
}
