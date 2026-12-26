using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Styling;

namespace Folium.Tests;

/// <summary>Presses controls with a pointer, without the press animation of the theme.</summary>
internal static class PointerPress
{
    /// <summary>Makes each button of the window change its size at once. The theme shrinks a pressed button for a moment, and on a slow machine a test can measure it before it has its size again.</summary>
    /// <param name="window">The window of the test.</param>
    public static void RemoveAnimation(Window window)
    {
        window.Styles.Add(new Style(selector => selector.Is<Button>())
        {
            Setters = { new Setter(Animatable.TransitionsProperty, value: null) },
        });
    }

    /// <summary>Presses with a pointer, so a layer in front of the control makes the test fail.</summary>
    /// <param name="window">The window of the test.</param>
    /// <param name="control">The control to press.</param>
    /// <param name="slowly">True to hold longer than the 75 ms that the theme takes to shrink a button.</param>
    public static void Tap(Window window, Control control, bool slowly = false)
    {
        control.BringIntoView();
        window.UpdateLayout();
        Point center = control.TranslatePoint(new Rect(control.Bounds.Size).Center, window)!.Value;
        window.MouseDown(center, MouseButton.Left);
        if (slowly)
        {
            Thread.Sleep(100);
        }

        window.MouseUp(center, MouseButton.Left);
        window.UpdateLayout();
    }
}
