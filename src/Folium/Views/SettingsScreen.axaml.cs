using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The goal, the shelves, the covers, the backup and the updates.</summary>
public partial class SettingsScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public SettingsScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void ExportBackupClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LibraryViewModel library)
        {
            await BackupPickers.ExportAsync(this, library).ConfigureAwait(true);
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
