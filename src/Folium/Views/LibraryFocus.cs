using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Folium.ViewModels;

namespace Folium.Views;

/// <summary>Moves focus to the first field of a screen when the screen opens.</summary>
/// <param name="root">The view that holds the fields.</param>
internal sealed class LibraryFocus(Control root)
{
    private LibraryViewModel? _observed;

    /// <summary>Follows a new data context. The previous one is released.</summary>
    /// <param name="context">The new data context. Other types are ignored.</param>
    public void Observe(object? context)
    {
        _observed?.PropertyChanged -= Changed;
        _observed = context as LibraryViewModel;
        _observed?.PropertyChanged += Changed;
    }

    private void Changed(object? sender, PropertyChangedEventArgs args)
    {
        if (_observed is not null && FirstField(_observed, args.PropertyName) is string field)
        {
            FocusLater(field);
        }
    }

    private static string? FirstField(LibraryViewModel library, string? changed)
    {
        return changed switch
        {
            // On the way back to a search the keyboard must not cover the results.
            nameof(LibraryViewModel.ShowFind) when library is { ShowFind: true, Add.Find.HasQuery: false } => "FindInput",
            nameof(LibraryViewModel.ShowEditor) when library.ShowEditor => "TitleField",
            nameof(LibraryViewModel.ShowAddBook) when library.ShowAddBook => "AddTitleInput",
            _ => null,
        };
    }

    private void FocusLater(string name)
    {
        Dispatcher.UIThread.Post(() => Field(name)?.Focus());
    }

    /// <summary>Finds the field on its screen. Each screen has its own name scope. A hidden field takes no focus.</summary>
    /// <param name="name">The name of the field.</param>
    private TextBox? Field(string name)
    {
        return root.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(field => string.Equals(field.Name, name, StringComparison.Ordinal) && field.IsEffectivelyVisible);
    }
}
