using Avalonia;
using Avalonia.Controls;

namespace Folium.Views;

/// <summary>A view with the pseudo-class :large at a text scale of 150% or more, so its styles can change the layout.</summary>
public class ScaledView : UserControl
{
    private const double LARGE_BODY_SIZE = 24;

    private static readonly StyledProperty<double> BodySizeProperty =
        AvaloniaProperty.Register<ScaledView, double>("BodySize");

    /// <summary>Starts to follow the text size.</summary>
    public ScaledView()
    {
        _ = Bind(BodySizeProperty, this.GetResourceObservable("FoliumBodyFontSize"));
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(UserControl);

    /// <inheritdoc />
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        base.OnPropertyChanged(change);
        if (change.Property == BodySizeProperty)
        {
            PseudoClasses.Set(":large", change.GetNewValue<double>() >= LARGE_BODY_SIZE);
        }
    }
}
