using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The screen that shows the personal library.</summary>
public partial class MainView : UserControl
{
    private readonly LibraryFocus _focus;

    /// <summary>Loads the view markup. The mutation compile does not run the Avalonia source generator.</summary>
    public MainView()
    {
        AvaloniaXamlLoader.Load(this);
        _focus = new LibraryFocus(this);
        Keyboard = new KeyboardSpace(this);
        DataContextChanged += (_, _) => _focus.Observe(DataContext);
    }

    /// <summary>The space that the view leaves for the screen keyboard.</summary>
    internal KeyboardSpace Keyboard { get; }

    private async void ExportBackupClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LibraryViewModel viewModel)
        {
            await BackupPickers.ExportAsync(this, viewModel).ConfigureAwait(true);
        }
    }

    private async void RestoreBackupClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LibraryViewModel viewModel)
        {
            await BackupPickers.RestoreAsync(this, viewModel).ConfigureAwait(true);
        }
    }
}
