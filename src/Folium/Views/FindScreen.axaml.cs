using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>The search for a saved or a new book.</summary>
public partial class FindScreen : ScaledView
{
    /// <summary>Loads the markup. The mutation compile does not run the Avalonia source generator.</summary>
    public FindScreen()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void ClearClick(object? sender, RoutedEventArgs e)
    {
        _ = this.FindControl<TextBox>("FindInput")?.Focus();
    }

    /// <summary>Takes the focus from the field after a submit, so that the keyboard does not cover the results.</summary>
    /// <param name="sender">The search field.</param>
    /// <param name="e">The released key.</param>
    private void FindKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is AddFlow { Find.WasSubmitted: true })
        {
            _ = this.FindControl<ScrollViewer>("FindScroll")?.Focus();
        }
    }
}
