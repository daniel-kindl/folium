using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class StatsScreenTests
{
    private static readonly Book[] Books =
    [
        YearStatsTests.Finished("Dune", "2026-02-03", 612),
        YearStatsTests.Finished("The Left Hand of Darkness and Other Long Stories", "2026-12-01", 1042),
        YearStatsTests.Finished("Emma", "2026"),
        YearStatsTests.Finished("Circe", "2024"),
        YearStatsTests.Finished("Ulysses", finishedOn: null),
    ];

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheStatsTheGoalAndTheDatesFitTheScreen(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();
            screen.AssertFits();
            screen.Press("Set a goal for 2026");
            screen.AssertFits();
            screen.Press("Save goal");
            Assert.Contains("Enter a number from 1 to 999.", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
            screen.Type("GoalInput", "12");
            screen.Press("Save goal");
            Assert.Contains("9 more to reach your goal of 12", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
            screen.Press("Change goal");
            screen.AssertFits();
            screen.Press("Remove goal");
            screen.Press("Add dates");
            screen.AssertFits();
            screen.Press("Ulysses, 2025");
            screen.AssertFits();
        }, scale, Books);
    }

    [Fact]
    public async Task ASlowPressLeavesTheButtonInItsPlace()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();
            screen.Press("Add dates");

            screen.PressSlowly("Ulysses, 2025");

            screen.AssertFits();
        }, 1, Books);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheKeyboardDoesNotCoverTheGoal(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();
            screen.Press("Set a goal for 2026");
            TextBox goal = screen.View.Named<TextBox>("GoalInput");
            Assert.True(goal.Focus());

            screen.View.Keyboard.Leave(new Rect(0, 450, 360, 350));
            screen.Update();

            Assert.True(screen.BoundsOf(screen.View.VisibleButton("Save goal")).Bottom <= 450);
            Assert.True(screen.BoundsOf(goal).Bottom <= 450);
        }, scale, Books);
    }

    [Fact]
    public async Task AYearIsChosenFromTheMenu()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            screen.Press("Year, 2026");
            screen.Choose("2024");

            _ = screen.View.VisibleButton("Year, 2024");
            Assert.Equal("1", screen.Library.Stats!.CountText);
        }, scale: 1, Books);
    }

    [Fact]
    public async Task AYearAddedInTheListChangesTheCount()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();
            Assert.Contains("1 finished book has no date", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Add dates");
            screen.Press("Ulysses, 2026");
            _ = screen.View.VisibleButton("Ulysses, 2026, selected");
            screen.Press("Done");

            Assert.Contains("4", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.DoesNotContain("1 finished book has no date", screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, Books);
    }

    [Fact]
    public async Task TheChartHasATextEquivalentInsteadOfItsParts()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            AutomationPeer chart = ControlAutomationPeer.CreatePeerForElement(screen.View.Named<ItemsControl>("MonthChart"));

            Assert.Equal("Finished by month: January 0, February 1, March 0, April 0, May 0, June 0, July 0, August 0, September 0, October 0, November 0, December 1", chart.GetName());
            Assert.True(chart.IsControlElement());
            Assert.Empty(SpokenParts(chart));
        }, scale: 1, Books);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task AMonthWithManyBooksStaysInTheChart(double scale)
    {
        Book[] books = [.. Enumerable.Range(1, 20).Select(day => YearStatsTests.Finished(string.Create(CultureInfo.InvariantCulture, $"Book {day}"), string.Create(CultureInfo.InvariantCulture, $"2026-03-{day:00}"))), YearStatsTests.Finished("Emma", "2026-04-01")];

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            MonthPile[] piles = [.. screen.View.GetVisualDescendants().OfType<MonthPile>()];
            Assert.Equal(12, piles.Length);
            Rect[] march = [.. piles[2].Children.Select(child => child.Bounds)];
            Assert.Equal(20, march.Length);
            Assert.All(march, block => Assert.True(block.Top >= 0 && block.Bottom <= piles[2].Bounds.Height + 0.01 && block.Height > 2 && block.Width > 8, block.ToString()));
            Assert.All(march.Zip(march.Skip(1)), pair => Assert.True(pair.Second.Bottom <= pair.First.Top, "The blocks overlap."));
            Assert.Equal(march[0].Height, piles[3].Children[0].Bounds.Height, tolerance: 0.6);
        }, scale, books);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ABookInTheChartHasALineThatStandsOutFromTheCard(bool dark)
    {
        await StackScreen.ShowAsync(screen =>
        {
            Application.Current!.RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light;
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            Panel block = Assert.IsType<Panel>(screen.View.GetVisualDescendants().OfType<BookSpine>().First(spine => spine.IsSolid && spine.IsEffectivelyVisible).Parent);
            Border line = Assert.IsType<Border>(block.Children[^1]);
            Border card = screen.View.Named<ItemsControl>("MonthChart").GetVisualAncestors().OfType<Border>().First(border => border.Classes.Contains("folium-card"));

            Assert.True(line.BorderThickness.Left >= 1);
            Assert.True(Contrast(line.BorderBrush, card.Background) >= 3);
        }, scale: 1, Books);
    }

    [Fact]
    public async Task TheDateChoicesOfABookFitOnOneLine()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();
            screen.Press("Add dates");
            AssertOneLine(screen, "Ulysses, 2026", "Ulysses, 2025", "Ulysses, Other year", "Ulysses, Exact date");

            screen.Press("Ulysses, 2025");
            AssertOneLine(screen, "Ulysses, 2026", "Ulysses, 2025, selected", "Ulysses, Other year", "Ulysses, Exact date");
        }, scale: 1, Books);
    }

    [Fact]
    public async Task BooksWithOnlyAYearShowTheLineWithoutAnEmptyChart()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            Assert.Contains("1 book has only a year: Dune", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.DoesNotContain("Finished by month", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.False(screen.View.Named<ItemsControl>("MonthChart").IsEffectivelyVisible);
        }, scale: 1, YearStatsTests.Finished("Dune", "2026"));
    }

    [Fact]
    public async Task AYearWithoutBooksShowsNoChartAndNoBar()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.ShowStatsCommand.Execute(parameter: null);
            screen.Update();

            string[] text = screen.View.VisibleText();
            Assert.Contains("Nothing finished in 2026 yet", text, StringComparer.Ordinal);
            Assert.Contains("2026", text, StringComparer.Ordinal);
            Assert.DoesNotContain("Finished by month", text, StringComparer.Ordinal);
            Assert.False(screen.View.Named<ProgressBar>("GoalBar").IsEffectivelyVisible);
            screen.AssertFits();
        }, scale: 2);
    }

    private static void AssertOneLine(StackScreen screen, params string[] names)
    {
        double[] tops = [.. names.Select(name => Math.Round(screen.BoundsOf(screen.View.VisibleButton(name)).Top, MidpointRounding.ToEven)).Distinct()];
        Assert.True(tops.Length == 1, string.Join(", ", tops));
    }

    private static double Contrast(IBrush? first, IBrush? second)
    {
        double[] light = [Luminance(first), Luminance(second)];
        return (light.Max() + 0.05) / (light.Min() + 0.05);
    }

    private static double Luminance(IBrush? brush)
    {
        Color color = Assert.IsType<ISolidColorBrush>(brush, exactMatch: false).Color;
        return (0.2126 * Linear(color.R)) + (0.7152 * Linear(color.G)) + (0.0722 * Linear(color.B));
    }

    private static double Linear(byte channel)
    {
        double value = channel / 255d;
        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }

    private static string[] SpokenParts(AutomationPeer peer)
    {
        return [.. peer.GetChildren().SelectMany(child => SpokenParts(child).Concat(child.IsControlElement() ? [child.GetClassName()] : []))];
    }
}
