using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>One book: progress, status, shelves, dates and edition.</summary>
public partial class BookScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public BookScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void StatusClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && DataContext is LibraryViewModel { SelectedBook: BookDetails book } library)
        {
            StatusMenu.Show(button, book.Row, library);
        }
    }

    private void DeleteMenuClick(object? sender, RoutedEventArgs e)
    {
        this.FindControl<Button>("DetailsMenuButton")?.Flyout?.Hide();
    }
}
