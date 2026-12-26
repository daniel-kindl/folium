using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Folium.Books;

namespace Folium.Tests;

/// <summary>What a screen reader hears about the controls.</summary>
[Collection("Avalonia UI")]
public sealed class ScreenReaderTests
{
    [Fact]
    public async Task TabsAndFiltersTellWhichOneIsSelected()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Assert.Equal((true, false), (IsSelected(screen, "Library"), IsSelected(screen, "Stats")));
            screen.Press("Stats");
            Assert.Equal((false, true), (IsSelected(screen, "Library"), IsSelected(screen, "Stats")));
            screen.AssertFits();

            screen.Press("Library");
            screen.Press("Title A–Z");
            screen.AssertFits();
        }, 1, search: null, new Book(Guid.NewGuid(), "Emma", "Jane Austen"));
    }

    [Fact]
    public async Task AScreenReaderSelectsAChoiceOnce()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Button stats = screen.View.VisibleButton("Stats");
            List<bool> heard = [];
            AutomationPeer peer = ControlAutomationPeer.CreatePeerForElement(stats);
            peer.PropertyChanged += (_, change) =>
            {
                if (change.Property == SelectionItemPatternIdentifiers.IsSelectedProperty)
                {
                    heard.Add((bool)change.NewValue!);
                }
            };
            int presses = 0;
            stats.Click += (_, _) => presses++;
            ISelectionItemProvider choice = peer.GetProvider<ISelectionItemProvider>()!;

            choice.Select();
            screen.Update();
            choice.Select();
            choice.AddToSelection();
            Assert.Equal(1, presses);
            Assert.Equal([true], heard);

            choice.RemoveFromSelection();
            Assert.Equal(2, presses);
        }, 1, search: null, new Book(Guid.NewGuid(), "Emma", "Jane Austen"));
    }

    /// <summary>TalkBack takes the role from the Android class name. Avalonia.Android 12.1 passes on its own class names.</summary>
    [Fact]
    public async Task ControlsHaveAnAndroidRole()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Assert.Equal("android.widget.Button", Role(screen.View.VisibleButton("Settings")));
            Assert.Equal("android.widget.Button", Role(screen.View.VisibleButton("Stats")));
            screen.Press("Emma, Jane Austen, To read");
            screen.Press("Edit book");
            Assert.Equal("android.widget.CheckBox", Role(screen.View.GetVisualDescendants().OfType<CheckBox>().First(item => item.IsEffectivelyVisible)));
            screen.Press("Cancel");
            screen.Press("Back");
            screen.Press("Settings");
            Assert.Equal("android.widget.Switch", Role(screen.View.GetVisualDescendants().OfType<ToggleSwitch>().First(item => item.IsEffectivelyVisible)));
            screen.Press("Shelves, 1 shelf");
            screen.Press("New shelf");
            Assert.Equal("android.widget.EditText", Role(screen.View.Named<TextBox>("ShelfNameField")));
        }, 1, search: null, new Book(Guid.NewGuid(), "Emma", "Jane Austen"));
    }

    private static string Role(Control control)
    {
        return ControlAutomationPeer.CreatePeerForElement(control).GetClassName();
    }

    private static bool? IsSelected(StackScreen screen, string name)
    {
        return ControlAutomationPeer.CreatePeerForElement(screen.View.VisibleButton(name)).GetProvider<ISelectionItemProvider>()?.IsSelected;
    }
}
