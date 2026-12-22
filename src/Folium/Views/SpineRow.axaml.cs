using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>One saved book as a normal spine, with its status button.</summary>
public partial class SpineRow : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public SpineRow()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void StatusClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Button { DataContext: BookRow row } button && this.FindAncestorOfType<MainView>()?.DataContext is LibraryViewModel library)
        {
            StatusMenu.Show(button, row, library);
        }
    }
}
