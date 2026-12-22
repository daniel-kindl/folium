using Avalonia.Controls;
using Avalonia.Headless;
using Folium.Books;
using Folium.Updates;
using Folium.ViewModels;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class SettingsScreenTests
{
    private static readonly Book Dune = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.ToRead, shelfIds: [StackScreen.ShelfId]);
    private static readonly string[] Parts = ["Library", "None in 2026", "1 shelf", "Keep covers on this device", "Backup", "Updates", "Check for updates daily", "Version 0.4.0"];

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task EachSettingIsOnOneScreenThatFits(double scale)
    {
        await ShowWithUpdatesAsync(screen =>
        {
            screen.Press("Settings");

            string[] texts = screen.View.VisibleText();
            Assert.All(Parts, part => Assert.Contains(part, texts, StringComparer.Ordinal));
            _ = screen.View.VisibleButton("Export backup");
            _ = screen.View.VisibleButton("Restore backup");
            _ = screen.View.VisibleButton("Check now");
            screen.AssertFits();

            screen.Press("Shelves, 1 shelf");
            Assert.True(screen.Library.ShowShelves);
            screen.AssertFits();
            screen.Press("New shelf");
            screen.AssertFits();
        }, scale);
    }

    [Fact]
    public async Task TheSwitchesSaveTheirSetting()
    {
        await ShowWithUpdatesAsync(screen =>
        {
            screen.Press("Settings");
            Assert.True(screen.Library.Updates!.ChecksEnabled);

            screen.Press("Keep covers on this device");
            screen.Press("Check for updates daily");

            Assert.Equal((true, false), (screen.Library.Covers.KeepsCovers, screen.Library.Updates.ChecksEnabled));
        }, scale: 1);
    }

    [Fact]
    public async Task TheGoalOfThisYearIsSetFromTheSettings()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.Stats!.Select(2024);
            screen.Press("Settings");
            Assert.DoesNotContain("Updates", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Goal, None in 2026");
            screen.Type("GoalInput", "12");
            screen.Press("Save goal");

            _ = screen.View.VisibleButton("Goal, 12 books in 2026");
            Assert.True(screen.Library.ShowSettings);
        }, scale: 1, Dune);
    }

    [Fact]
    public async Task AShelfIsAddedRenamedAndDeletedFromTheList()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Settings");
            screen.Press("Shelves, 1 shelf");
            Assert.Contains("1 book", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("New shelf");
            screen.Type("ShelfNameField", "favourites");
            screen.Press("Save shelf");
            Assert.True(screen.Library.ShelfState!.ShowName);
            Assert.NotNull(screen.Library.ShelfState.ShelfNameError);
            screen.Type("ShelfNameField", "Czech");
            screen.Press("Save shelf");
            Assert.Equal(["Czech", "Favourites"], screen.Library.ShelfState.Rows.Select(row => row.Name), StringComparer.Ordinal);

            screen.Press("Rename Favourites");
            Assert.Equal("Favourites", screen.View.Named<TextBox>("ShelfNameField").Text);
            screen.Type("ShelfNameField", "Best");
            screen.Press("Save shelf");
            screen.Press("New shelf");
            Assert.Equal("", screen.View.Named<TextBox>("ShelfNameField").Text);
            screen.Press("Cancel");

            screen.Press("Delete Best");
            screen.Press("Delete shelf");

            Assert.Equal("Czech", Assert.Single(screen.Library.ShelfState.Rows).Name);
            Assert.Empty(Assert.Single(screen.Library.Books).ShelfIds);
        }, scale: 1, Dune);
    }

    [Fact]
    public void BackGoesToTheScreenThatOpenedTheShelves()
    {
        LibraryViewModel library = StackScreen.Open(Dune);
        library.ShowSettingsCommand.Execute(parameter: null);
        library.ShowShelvesCommand.Execute(parameter: null);
        library.ShelfState!.NewShelfCommand.Execute(parameter: null);
        Assert.Equal("Shelves", library.Heading);

        Assert.True(library.GoBack());
        Assert.Equal((false, true), (library.ShelfState.ShowName, library.ShowShelves));
        Assert.True(library.GoBack());
        Assert.True(library.ShowSettings);
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);

        library.ToggleFilterSheetCommand.Execute(parameter: null);
        library.ShowShelvesCommand.Execute(parameter: null);
        Assert.True(library.GoBack());
        Assert.Equal((true, false), (library.ShowLibrary, library.ShowFilterSheet));
    }

    [Fact]
    public async Task AnUpdateIsOfferedInTheSettingsToo()
    {
        await ShowWithUpdatesAsync(screen =>
        {
            screen.Press("Settings");
            screen.Press("Check now");
            screen.Update();

            Assert.Contains("Folium 0.5.0 is available", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
        }, scale: 1);
    }

    private static async Task ShowWithUpdatesAsync(Action<StackScreen> test, double scale)
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("folium-settings-");
        HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await using (session.ConfigureAwait(false))
        {
            await session.Dispatch(() =>
            {
                using UpdateViewModel updates = new(new UpdateCheckService(new NewRelease(), new UpdateSettingsFile(Path.Combine(directory.FullName, "updates.json"))), installer: null, "0.4.0");
                StackScreen.Show(test, scale, StackScreen.Open(search: null, updates, Dune));
            }, TestContext.Current.CancellationToken).ConfigureAwait(false);
        }

        directory.Delete(recursive: true);
    }

    private sealed class NewRelease : IReleaseSource
    {
        public Task<ReleaseInfo?> GetLatestAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<ReleaseInfo?>(new(SemVersion.Parse("0.5.0"), new Uri("https://example.test/folium.apk"), 100, "Notes", new Uri("https://example.test/release")));
        }
    }
}
