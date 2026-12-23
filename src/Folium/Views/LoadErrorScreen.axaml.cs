using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The message when the library cannot be opened.</summary>
public partial class LoadErrorScreen : ScaledView
{
    /// <summary>Loads the markup.</summary>
    public LoadErrorScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private async void RestoreBackupClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LibraryViewModel library)
        {
            await BackupPickers.RestoreAsync(this, library).ConfigureAwait(true);
        }
    }
}
