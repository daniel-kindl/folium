using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Folium.Storage;
using Folium.Updates;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class CoverQuestionTests
{
    private const string QUESTION = "Keep covers on this device?";

    [Fact]
    public async Task TheFirstSaveAsksAndTheAnswerSavesTheBook()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Find or add");
            screen.Type("FindInput", "Dune");
            screen.PressEnter();
            screen.Press("Dune, Frank Herbert, 1965, English");
            Assert.True(screen.View.Named<CoverTile>("AddCover").IsEffectivelyVisible);
            screen.Press("Add to library");
            Assert.Contains(QUESTION, screen.View.VisibleText(), StringComparer.Ordinal);

            Assert.True(screen.Library.GoBack());
            screen.Update();
            Assert.DoesNotContain(QUESTION, screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.Empty(screen.Library.Books);

            screen.Press("Add to library");
            screen.Press("Keep covers");
            Assert.False(Assert.Single(screen.Library.Books).Metadata!.Cover.IsEmpty);
            Assert.DoesNotContain(QUESTION, screen.View.VisibleText(), StringComparer.Ordinal);
        }, scale: 1, new FakeOpenLibrary());
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public async Task LargeTextPutsTheTitleUnderTheCover(double scale, bool isUnder)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Press("Find or add");
            screen.Type("FindInput", "Dune");
            screen.PressEnter();
            screen.Press("Dune, Frank Herbert, 1965, English");

            Rect cover = screen.BoundsOf(screen.View.Named<CoverTile>("AddCover"));
            Rect title = screen.BoundsOf(screen.View.Named<TextBlock>("AddTitle"));
            Assert.Equal((isUnder, !isUnder), (title.Top >= cover.Bottom, title.Left >= cover.Right));
        }, scale, new FakeOpenLibrary());
    }

    [Fact]
    public async Task OnlyAChangeInSettingsIsAnAnswer()
    {
        string directory = Directory.CreateTempSubdirectory("folium-cover-question-").FullName;
        await using HeadlessUnitTestSession session = HeadlessUnitTestSession.StartNew(typeof(App));
        await session.Dispatch(() =>
        {
            UpdateCheckService checks = new(new NoRelease(), new UpdateSettingsFile(Path.Combine(directory, "updates.json")));
            using UpdateViewModel updates = new(checks, installer: null, "0.4.0");
            LibraryViewModel library = LibraryViewModel.Open(new FileBookStore(Path.Combine(directory, "library.json")), new FakeOpenLibrary(), updates);
            MainView view = new() { DataContext = library };
            Window window = new() { Content = view, Width = 360, Height = 800 };
            window.Show();
            updates.ToggleSettingsCommand.Execute(parameter: null);
            window.UpdateLayout();
            CheckBox setting = view.Named<CheckBox>("KeepCoversSetting");
            Assert.True(setting.IsEffectivelyVisible);
            Assert.False(setting.IsChecked);
            updates.CloseSettingsCommand.Execute(parameter: null);
            window.UpdateLayout();
            Assert.False(library.Covers.IsAnswered);

            setting.IsChecked = true;

            Assert.Equal((true, true), (library.Covers.IsAnswered, library.Covers.KeepsCovers));
            window.Close();
        }, TestContext.Current.CancellationToken);
        Directory.Delete(directory, recursive: true);
    }

    private sealed class NoRelease : IReleaseSource
    {
        public Task<ReleaseInfo?> GetLatestAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult<ReleaseInfo?>(null);
        }
    }
}
