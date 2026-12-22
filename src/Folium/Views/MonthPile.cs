using Avalonia;
using Avalonia.Controls;

namespace Folium.Views;

/// <summary>Stacks one block for each child from the bottom. The blocks get lower when there are too many for the height.</summary>
public sealed class MonthPile : Panel
{
    private const double LARGEST_STEP = 33;
    private const double LARGEST_GAP = 3;

    /// <summary>Backing property for the number of blocks in the highest stack of the chart.</summary>
    public static readonly StyledProperty<int> HighestProperty = AvaloniaProperty.Register<MonthPile, int>(nameof(Highest), 1);

    static MonthPile()
    {
        AffectsArrange<MonthPile>(HighestProperty);
    }

    /// <summary>The number of blocks in the highest stack, so that a block has the same height in each month.</summary>
    public int Highest
    {
        get => GetValue(HighestProperty);
        set => SetValue(HighestProperty, value);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        double step = Math.Min(LARGEST_STEP, finalSize.Height / Math.Max(1, Highest));
        double gap = Math.Min(LARGEST_GAP, step / 4);
        for (int index = 0; index < Children.Count; index++)
        {
            Children[index].Arrange(new Rect(0, finalSize.Height - ((index + 1) * step) + gap, finalSize.Width, step - gap));
        }

        return finalSize;
    }
}
