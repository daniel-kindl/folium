using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Folium.Views;

namespace Folium.Tests;

/// <summary>Finds controls in every screen of a view. Each screen has its own name scope, so FindControl sees only one.</summary>
internal static class ViewSearch
{
    /// <summary>The app and the two screens that open over it, each without a library.</summary>
    public static UserControl[] ThemedScreens()
    {
        return [new MainView(), new FindScreen(), new AddBookScreen()];
    }

    /// <summary>Two views at the same time can fail at random, so each class with a view must run in this collection.</summary>
    public static void RequireViewCollection()
    {
        Assert.Equal("Avalonia UI", TestContext.Current.TestCollection?.TestCollectionDisplayName);
    }

    /// <summary>The first normal text of the view. A placeholder and an error have their own colors.</summary>
    /// <param name="root">The view to search.</param>
    public static TextBlock FirstText(this Control root)
    {
        return root.GetVisualDescendants().OfType<TextBlock>().First(text => text.TemplatedParent is null && !text.Classes.Contains("folium-error"));
    }

    public static T Named<T>(this Control root, string name) where T : Control
    {
        return root.GetVisualDescendants().OfType<T>().Single(control => string.Equals(control.Name, name, StringComparison.Ordinal));
    }

    public static Button VisibleButton(this Control root, string accessibleName)
    {
        return root.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible
            && string.Equals(ControlAutomationPeer.CreatePeerForElement(button).GetName(), accessibleName, StringComparison.Ordinal));
    }

    /// <summary>The pairs of buttons in one scroll area that are closer than 8 units. Stacked spines have their own rule.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] CrowdedButtons(this Control root)
    {
        (Button Button, Rect Bounds)[] targets = [.. root.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button is { Content: not null, IsHitTestVisible: true } and not RepeatButton
                && !button.Classes.Contains("folium-spine") && !button.Classes.Contains("folium-spine-icon"))
            .Select(button => (button, new Rect(button.TranslatePoint(default, root)!.Value, button.Bounds.Size)))];
        return [.. targets.SelectMany((first, index) => targets.Skip(index + 1)
            .Where(second => ReferenceEquals(first.Button.FindAncestorOfType<ScaledView>(), second.Button.FindAncestorOfType<ScaledView>())
                && ReferenceEquals(first.Button.FindAncestorOfType<ScrollViewer>(), second.Button.FindAncestorOfType<ScrollViewer>())
                && first.Bounds.Inflate(7.5).Intersects(second.Bounds))
            .Select(second => $"{Name(first.Button)} {first.Bounds} - {Name(second.Button)} {second.Bounds}"))];
    }

    /// <summary>The tabs and choices that do not tell a screen reader whether they are selected.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] SilentChoices(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && (button.Classes.Contains("folium-chip") || button.Classes.Contains("folium-tab"))
                && ControlAutomationPeer.CreatePeerForElement(button).GetProvider<ISelectionItemProvider>()?.IsSelected
                    != (button.Classes.Contains("folium-primary") || button.Classes.Contains("folium-selected")))
            .Select(button => $"{Name(button)}")];
    }

    /// <summary>The controls whose help text does not repeat the name. Android reads the help text in place of the name.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] HiddenNames(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<Control>().Where(control => control.IsEffectivelyVisible)
            .Select(control => (Name: AutomationProperties.GetName(control), Help: AutomationProperties.GetHelpText(control)))
            .Where(text => text.Help?.StartsWith($"{text.Name}, ", StringComparison.Ordinal) == false)
            .Select(text => $"{text.Name} - {text.Help}")];
    }

    /// <summary>The buttons that are smaller than 48 x 48 units.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] SmallButtons(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button is not RepeatButton && button.Bounds is not { Width: >= 48, Height: >= 48 })
            .Select(button => $"{Name(button)} {button.Bounds}")];
    }

    /// <summary>The filled buttons after the first one, in the open sheet or on the screen. A selected choice and an update offer do not count.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] ExtraFilledButtons(this Control root)
    {
        Border? sheet = root.GetVisualDescendants().OfType<Border>()
            .LastOrDefault(border => border.IsEffectivelyVisible && (border.Classes.Contains("folium-sheet") || border.Classes.Contains("folium-dialog")));
        return [.. (sheet ?? root).GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button is not ChoiceButton && (button.Classes.Contains("folium-primary") || button.Classes.Contains("folium-on-spine")) && button.FindAncestorOfType<UpdateCards>() is null)
            .Skip(1).Select(button => $"{Name(button)}")];
    }

    /// <summary>The texts that end in an ellipsis or are wider than their space.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] CutText(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && (text.TextLayout.TextLines.Any(line => line.HasCollapsed) || text.TextLayout.Width > text.Bounds.Width + 1))
            .Select(text => text.Text ?? "")];
    }

    /// <summary>The texts of one panel that are drawn over each other.</summary>
    /// <param name="root">The view to search.</param>
    public static string[] OverlappingText(this Control root)
    {
        return [.. root.GetVisualDescendants().OfType<Panel>().Where(panel => panel.IsEffectivelyVisible).SelectMany(panel =>
        {
            TextBlock[] texts = [.. panel.Children.OfType<TextBlock>().Where(text => text.IsVisible && text.Text?.Length > 0)];
            return texts.SelectMany((first, index) => texts.Skip(index + 1).Where(second => first.Bounds.Deflate(1).Intersects(second.Bounds.Deflate(1)))
                .Select(second => $"{first.Text} - {second.Text}"));
        })];
    }

    private static string? Name(Button button)
    {
        return ControlAutomationPeer.CreatePeerForElement(button).GetName();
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
