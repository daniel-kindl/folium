using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Folium.Tests;

/// <summary>Shows what was on the screen when a view test failed.</summary>
internal static class ScreenReport
{
    /// <summary>Runs a test. On a failure, writes the visible text and the button names to the test output.</summary>
    /// <param name="root">The view under test.</param>
    /// <param name="output">The output of the test.</param>
    /// <param name="test">The test.</param>
    public static void OnFailure(Control root, ITestOutputHelper? output, Action test)
    {
        try
        {
            test();
        }
        catch
        {
            output?.WriteLine(Describe(root));
            throw;
        }
    }

    /// <summary>The visible text and the names of the visible buttons.</summary>
    /// <param name="root">The view to describe.</param>
    private static string Describe(Control root)
    {
        IEnumerable<string?> buttons = root.GetVisualDescendants().OfType<Button>()
            .Where(button => button is not RepeatButton && button.IsEffectivelyVisible)
            .Select(button => ControlAutomationPeer.CreatePeerForElement(button).GetName());
        return $"On the screen: {string.Join(" | ", root.VisibleText())}{Environment.NewLine}Buttons: {string.Join(" | ", buttons)}";
    }
}
