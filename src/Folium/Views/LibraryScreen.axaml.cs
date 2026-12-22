using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The library: the books being read, then every other book.</summary>
public partial class LibraryScreen : ScaledView
{
    private readonly LibraryFocus _focus;

    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public LibraryScreen()
    {
        AvaloniaXamlLoader.Load(this);
        _focus = new LibraryFocus(this);
        DataContextChanged += (_, _) => _focus.Observe(DataContext);
    }

    private void StatusClick(object? sender, RoutedEventArgs e)
    {
        e.Handled = true;
        if (sender is Button { DataContext: BookRow row } button && DataContext is LibraryViewModel library)
        {
            StatusMenu.Show(button, row, library);
        }
    }

    private async void RestoreBackupClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LibraryViewModel library)
        {
            await BackupPickers.RestoreAsync(this, library).ConfigureAwait(true);
        }
    }
}
