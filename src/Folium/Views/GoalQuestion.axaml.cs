using Avalonia.Markup.Xaml;

namespace Folium.Views;

/// <summary>The question for the goal of a year.</summary>
public partial class GoalQuestion : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public GoalQuestion()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
