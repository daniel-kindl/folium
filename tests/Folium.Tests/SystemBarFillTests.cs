using Avalonia;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class SystemBarFillTests
{
    private static readonly Book Dune = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 600, Progress = 150 };

    [Fact]
    public async Task TheBarContinuesBehindTheNavigationButtons()
    {
        await StackScreen.ShowAsync(screen =>
        {
            BottomBar bar = screen.View.GetVisualDescendants().OfType<BottomBar>().Single();
            SystemBarFill fill = bar.GetVisualDescendants().OfType<SystemBarFill>().Single();
            Rect before = screen.BoundsOf(bar);

            fill.Fill(height: 48);
            screen.Update();

            Assert.Equal(before, screen.BoundsOf(bar));
            Assert.Equal(new Rect(before.X, before.Bottom, before.Width, 48), screen.BoundsOf(fill));
            Assert.DoesNotContain(fill.GetVisualAncestors().TakeWhile(parent => !ReferenceEquals(parent, screen.View.GetVisualParent())), parent => parent.ClipToBounds);
        }, scale: 1, Dune);
    }

    [Fact]
    public async Task EachBarAndSheetContinuesInItsOwnColorBehindTheNavigationButtons()
    {
        await StackScreen.ShowAsync(screen =>
        {
            SystemBarFill[] fills = [.. screen.View.GetLogicalDescendants().OfType<SystemBarFill>()];
            // A hidden screen has no colors or parents yet, so show all of them.
            foreach (Control hidden in fills.SelectMany(fill => fill.GetSelfAndLogicalAncestors()).OfType<Control>())
            {
                hidden.SetCurrentValue(Visual.IsVisibleProperty, value: true);
            }

            screen.Update();
            string[] places = [.. fills.Select(fill => fill.FindLogicalAncestorOfType<UserControl>()!.GetType().Name).Order(StringComparer.Ordinal)];
            Assert.Equal(
                ["AddBookScreen", "BottomBar", "CoverQuestion", "DatesScreen", "FilterSheet", "GoalQuestion", "MainView", "MainView", "ReadingSheets", "RestoreScreen", "ShelfNameQuestion"],
                places);

            Window window = Assert.IsType<Window>(TopLevel.GetTopLevel(screen.View));
            foreach (ThemeVariant theme in new[] { ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.Light })
            {
                window.RequestedThemeVariant = theme;
                screen.Update();
                Assert.All(fills, fill =>
                {
                    Border bar = fill.GetVisualParent()!.GetVisualChildren().OfType<Border>()
                        .First(border => border.Classes.Contains("folium-nav-bar") || border.Classes.Contains("folium-sheet"));
                    Assert.Equal(ColorOf(bar), ColorOf(fill));
                    Assert.DoesNotContain(fill.GetVisualAncestors().TakeWhile(parent => !ReferenceEquals(parent, screen.View.GetVisualParent())), parent => parent.ClipToBounds);
                });
            }
        }, scale: 1, Dune);

        static Color ColorOf(Border border)
        {
            return Assert.IsType<ISolidColorBrush>(border.Background, exactMatch: false).Color;
        }
    }
}
