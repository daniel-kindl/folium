using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class DesignAssetTests
{
    private const string CZECH = "Příliš žluťoučký kůň úpěl ďábelské ódy";
    private const string OTHER_SCRIPTS = "ΩμέγαКнига";
    private static readonly string[] FontFaces = ["AtkinsonHyperlegibleNext-Regular", "AtkinsonHyperlegibleNext-SemiBold", "BricolageGrotesque-Bold", "NotoSans-Regular", "NotoSans-SemiBold"];
    private static readonly string[] Icons = ["FoliumLibraryIcon", "FoliumBookIcon", "FoliumAddIcon", "FoliumEditIcon", "FoliumDeleteIcon", "FoliumSearchIcon", "FoliumToReadIcon", "FoliumReadingIcon", "FoliumReadIcon", "FoliumTimeIcon", "FoliumErrorIcon", "FoliumBackIcon", "FoliumOverflowIcon", "FoliumEmptyIcon", "FoliumOnlineIcon", "FoliumOfflineIcon", "FoliumRetryIcon", "FoliumExportBackupIcon", "FoliumRestoreBackupIcon", "FoliumStatsIcon", "FoliumViewListIcon", "FoliumLessIcon", "FoliumClearIcon", "FoliumCheckIcon", "FoliumExpandIcon", "FoliumSettingsIcon"];

    [Fact]
    public async Task AppEmbedsFontFacesAndLucideGeometry()
    {
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            foreach (string face in FontFaces)
            {
                using Stream font = AssetLoader.Open(new Uri($"avares://Folium/Assets/Fonts/{face}.ttf"));
                Assert.True(font.Length > 0);
            }

            foreach (string icon in Icons)
            {
                Assert.True(Application.Current!.Resources.TryGetResource(icon, ThemeVariant.Light, out object? value), icon);
                _ = Assert.IsType<GeometryGroup>(value);
            }

            TextBlock text = new() { Text = "Folium" };
            TextBlock heading = new() { Text = "Folium", Classes = { "folium-title" } };
            Window window = new() { Content = new StackPanel { Children = { text, heading } }, Width = 160, Height = 96 };
            window.Show();
            window.UpdateLayout();
            AssertGlyphs(text.FontFamily, FontWeight.Normal, "Atkinson Hyperlegible Next", CZECH);
            AssertGlyphs(text.FontFamily, FontWeight.SemiBold, "Atkinson Hyperlegible Next", CZECH);
            AssertGlyphs(heading.FontFamily, FontWeight.Bold, "Bricolage Grotesque", CZECH);
            AssertFallback(text.FontFamily, FontWeight.Normal);
            AssertFallback(heading.FontFamily, FontWeight.Bold);
            window.Close();
        }, TestContext.Current.CancellationToken);
    }

    [Fact]
    public void DesignAssetHashesMatchTheirSourceRecord()
    {
        string root = RepositoryRoot();
        using JsonDocument record = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "docs", "design", "assets.json")));
        foreach (JsonElement group in record.RootElement.EnumerateObject().Select(property => property.Value))
        {
            string license = group.GetProperty("licenseFile").GetString()!;
            Assert.True(File.Exists(Path.Combine(root, license)), license);
            foreach (JsonElement file in group.GetProperty("files").EnumerateArray())
            {
                string path = file.GetProperty("path").GetString()!;
                string expected = file.GetProperty("sha256").GetString()!.ToUpperInvariant();
                byte[] bytes = File.ReadAllBytes(Path.Combine(root, path));
                string actual = Convert.ToHexString(SHA256.HashData(bytes));
                Assert.Equal(expected, actual);
            }
        }
    }

    private static string RepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Folium.slnx")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The repository root was not found from the test output directory.");
    }

    private static void AssertGlyphs(FontFamily family, FontWeight weight, string name, string text)
    {
        Assert.True(FontManager.Current.TryGetGlyphTypeface(new Typeface(family, FontStyle.Normal, weight), out GlyphTypeface? typeface));
        Assert.Contains(name, typeface.FamilyName, StringComparison.Ordinal);
        Assert.Equal(weight, typeface.Weight);
        foreach (int codepoint in text)
        {
            Assert.True(typeface.CharacterToGlyphMap.TryGetGlyph(codepoint, out _), $"U+{codepoint:X4} in {name}");
        }
    }

    private static void AssertFallback(FontFamily family, FontWeight weight)
    {
        foreach (int codepoint in OTHER_SCRIPTS)
        {
            Assert.True(FontManager.Current.TryMatchCharacter(codepoint, FontStyle.Normal, weight, FontStretch.Normal, family, CultureInfo.InvariantCulture, out Typeface match));
            Assert.True(FontManager.Current.TryGetGlyphTypeface(match, out GlyphTypeface? typeface));
            Assert.Contains("Noto Sans", typeface.FamilyName, StringComparison.Ordinal);
            Assert.True(typeface.CharacterToGlyphMap.TryGetGlyph(codepoint, out _), $"U+{codepoint:X4}");
        }
    }
}
