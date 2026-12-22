using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The finished books of one year, by month and against a goal.</summary>
public partial class StatsScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public StatsScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void YearClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Button button || DataContext is not StatsViewModel stats)
        {
            return;
        }

        MenuFlyout menu = new() { Placement = PlacementMode.BottomEdgeAlignedLeft };
        foreach (YearChoice choice in stats.Years)
        {
            MenuItem item = new() { Header = choice.Text, ToggleType = MenuItemToggleType.Radio, IsChecked = choice.IsSelected };
            item.Click += (_, _) => stats.Select(choice.Year);
            _ = menu.Items.Add(item);
        }

        menu.ShowAt(button);
    }
}
