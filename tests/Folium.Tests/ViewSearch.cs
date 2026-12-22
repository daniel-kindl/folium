using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace Folium.Tests;

/// <summary>Finds controls in every screen of a view. Each screen has its own name scope, so FindControl sees only one.</summary>
internal static class ViewSearch
{
    public static T Named<T>(this Control root, string name) where T : Control
    {
        return root.GetVisualDescendants().OfType<T>().Single(control => string.Equals(control.Name, name, StringComparison.Ordinal));
    }

    public static Button VisibleButton(this Control root, string accessibleName)
    {
        return root.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible
            && string.Equals(ControlAutomationPeer.CreatePeerForElement(button).GetName(), accessibleName, StringComparison.Ordinal));
    }

    public static string[] VisibleText(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && text.Text?.Length > 0).Select(text => text.Text!)];
    }

    public static void Activate(this Button button)
    {
        Assert.True(button.Focus());
        TopLevel top = TopLevel.GetTopLevel(button)!;
        top.KeyPressQwerty(PhysicalKey.Space, RawInputModifiers.None);
        top.KeyReleaseQwerty(PhysicalKey.Space, RawInputModifiers.None);
    }
}
