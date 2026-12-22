using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class BookSpineTests
{
    private static readonly (string Part, string Suffix)[] Parts = [("fill", ""), ("unread", "Unread"), ("ink", "Ink")];

    [Theory]
    [InlineData(ReadingStatus.Finished, 100, 1, 296)]
    [InlineData(ReadingStatus.Finished, 450, 1, 348)]
    [InlineData(ReadingStatus.ToRead, 800, 1, 400)]
    [InlineData(ReadingStatus.ToRead, null, 1, 340)]
    [InlineData(ReadingStatus.Reading, 100, 1, 400)]
    [InlineData(ReadingStatus.Finished, 100, 1.5, 400)]
    public async Task TheWidthFollowsThePageCountAndTheTextSize(ReadingStatus status, int? pageCount, double textScale, double expected)
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            App app = Assert.IsType<App>(Application.Current);
            app.ApplySystemFontScale(textScale);
            BookSpine spine = Show(Row(status, pageCount), ThemeVariant.Light);

            Assert.Equal(expected, spine.Bounds.Width, tolerance: 1);
            app.ApplySystemFontScale(1);
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void TheFillShowsTheStatus()
    {
        Assert.Equal(10, BookSpine.FillWidth(Row(ReadingStatus.ToRead, 304), 400));
        Assert.Equal(184, BookSpine.FillWidth(Row(ReadingStatus.Reading, 304, progress: 140), 400));
        Assert.Equal(0, BookSpine.FillWidth(Row(ReadingStatus.Reading, 304), 400));
        Assert.Equal(400, BookSpine.FillWidth(Row(ReadingStatus.Finished, 304), 400));
    }

    [Fact]
    public async Task TheInkFollowsTheStatusAndTheTheme()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            BookRow finished = Row(ReadingStatus.Finished, 304) with { Colour = "ochre" };
            Assert.Equal(Resource("FoliumSpineOchreInkBrush", ThemeVariant.Dark), Colour(Show(finished, ThemeVariant.Dark).Ink));

            BookSpine spine = Show(Row(ReadingStatus.ToRead, 304), ThemeVariant.Dark);
            Assert.Equal(Resource("FoliumTextBrush", ThemeVariant.Dark), Colour(spine.Ink));
            spine.Book = finished;
            Assert.Equal(Resource("FoliumSpineOchreInkBrush", ThemeVariant.Dark), Colour(spine.Ink));
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task SpineBrushesMatchCanonicalTokens()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            using JsonDocument tokens = JsonDocument.Parse(File.ReadAllText(TokenPath()));
            JsonProperty[] spines = [.. tokens.RootElement.GetProperty("spine").EnumerateObject()];
            Assert.Equal(7, spines.Length);
            foreach (JsonProperty spine in spines)
            {
                string key = "FoliumSpine" + char.ToUpperInvariant(spine.Name[0]) + spine.Name[1..];
                foreach ((string part, string suffix) in Parts)
                {
                    Color expected = Color.Parse(spine.Value.GetProperty(part).GetString()!);
                    Assert.Equal(expected, Resource(key + suffix + "Brush", ThemeVariant.Light));
                    Assert.Equal(expected, Resource(key + suffix + "Brush", ThemeVariant.Dark));
                }
            }
        }, TestContext.Current.CancellationToken);
    }

    private static string TokenPath()
    {
        DirectoryInfo directory = new(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "Folium.slnx")))
        {
            directory = directory.Parent ?? throw new DirectoryNotFoundException("The repository root was not found.");
        }

        return Path.Combine(directory.FullName, "docs", "design", "tokens.json");
    }

    private static BookSpine Show(BookRow row, ThemeVariant theme)
    {
        BookSpine spine = new() { Book = row, HorizontalAlignment = HorizontalAlignment.Left, Child = new Border { Height = 50 } };
        Window window = new() { Content = spine, Width = 400, Height = 200, RequestedThemeVariant = theme };
        window.Show();
        window.UpdateLayout();
        return spine;
    }

    private static BookRow Row(ReadingStatus status, int? pageCount, int progress = 0)
    {
        Book book = new(Guid.NewGuid(), "Dune", "Frank Herbert", status) { PageCount = pageCount };
        return BookRow.Create(status == ReadingStatus.Reading ? book with { Progress = progress } : book, ReadingStatusText.Label(status), shelves: null);
    }

    private static Color Resource(string key, ThemeVariant theme)
    {
        Assert.True(Application.Current!.Resources.TryGetResource(key, theme, out object? value), key);
        return Colour(value as IBrush);
    }

    private static Color Colour(IBrush? brush)
    {
        return Assert.IsType<SolidColorBrush>(brush).Color;
    }
}
