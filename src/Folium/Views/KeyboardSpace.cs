using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;

namespace Folium.Views;

/// <summary>Keeps a view above the screen keyboard. An edge-to-edge Android window does not get smaller for it.</summary>
internal sealed class KeyboardSpace
{
    private readonly UserControl _view;
    private IInputPane? _keyboard;

    /// <summary>Starts to follow the keyboard while the view is on screen.</summary>
    /// <param name="view">The view that fills the window.</param>
    public KeyboardSpace(UserControl view)
    {
        _view = view;
        view.AttachedToVisualTree += (_, _) => Follow(TopLevel.GetTopLevel(view)?.InputPane);
        view.DetachedFromVisualTree += (_, _) => Follow(keyboard: null);
    }

    /// <summary>Moves the content of the view above the keyboard and keeps the focused field in sight.</summary>
    /// <param name="keyboard">The part of the window behind the keyboard. Empty when the keyboard is closed.</param>
    public void Leave(Rect keyboard)
    {
        if (_view.Content is Control content)
        {
            // The view padding is not used here: Avalonia keeps the system bars clear with it.
            content.Margin = new Thickness(0, 0, 0, Covered(keyboard));
        }

        _view.UpdateLayout();
        if (TopLevel.GetTopLevel(_view)?.FocusManager?.GetFocusedElement() is Control field)
        {
            field.BringIntoView();
        }
    }

    private double Covered(Rect keyboard)
    {
        Point? top = TopLevel.GetTopLevel(_view)?.TranslatePoint(keyboard.TopLeft, _view);
        return keyboard.Height > 0 && top is { } point ? Math.Max(0, _view.Bounds.Height - _view.Padding.Bottom - point.Y) : 0;
    }

    private void Follow(IInputPane? keyboard)
    {
        _keyboard?.StateChanged -= KeyboardChanged;
        _keyboard = keyboard;
        _keyboard?.StateChanged += KeyboardChanged;
    }

    private void KeyboardChanged(object? sender, InputPaneStateEventArgs e)
    {
        Leave(e.NewState == InputPaneState.Open ? e.EndRect : default);
    }
}
