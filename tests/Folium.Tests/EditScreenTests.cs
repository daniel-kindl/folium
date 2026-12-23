using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Folium.Books;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class EditScreenTests
{
    private static readonly Book Dune = new(Guid.NewGuid(), "Dune", "Frank Herbert", ReadingStatus.Reading) { PageCount = 600, Progress = 150 };

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheEditScreenFits(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(Dune.Id);
            screen.Update();
            screen.Press("Edit book");

            Assert.True(screen.Library.ShowEditor);
            screen.AssertFits();
        }, scale, Dune);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheEditScreenOfAnImportedBookFits(double scale)
    {
        BookMetadata metadata = new("/works/OL1W", "/books/OL2M", "Ace", "1965", "123", "First", "eng", "A desert planet.", CoverId: null, default);

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(Dune.Id);
            screen.Update();
            screen.Press("Edit book");

            Assert.Contains("Open Library details", screen.View.VisibleText(), StringComparer.Ordinal);
            screen.AssertFits();
        }, scale, Dune with { Metadata = metadata });
    }

    [Fact]
    public async Task LargeTextLeavesRoomForTheTitleAndTheAuthorAboveTheKeyboard()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(Dune.Id);
            screen.Update();
            screen.Press("Edit book");
            TextBox author = screen.View.GetVisualDescendants().OfType<TextBox>().Single(field => string.Equals(field.Text, "Frank Herbert", StringComparison.Ordinal));
            Assert.True(screen.View.Named<TextBox>("TitleField").Focus());

            screen.View.Keyboard.Leave(new Rect(0, 450, 360, 350));
            screen.Update();

            Rect save = screen.BoundsOf(screen.View.VisibleButton("Save book"));
            Assert.Equal(save.Top, screen.BoundsOf(screen.View.VisibleButton("Cancel")).Top);
            Assert.True(screen.BoundsOf(author).Bottom <= save.Top, $"{screen.BoundsOf(author)} {save}");
        }, scale: 2, Dune);
    }

    [Fact]
    public async Task TheTextOfARowKeepsItsOwnAlignmentAndWrapping()
    {
        await StackScreen.ShowAsync(screen =>
        {
            Button plain = new() { Content = "Save" };
            TextBlock title = new() { Text = "Title" };
            TextBlock spine = new() { Text = "Spine" };
            Button row = new() { Content = new Grid { Children = { title } } };
            screen.View.Content = new StackPanel { Children = { plain, row, new Button { Content = spine } } };
            screen.Update();

            TextBlock text = Assert.IsType<TextBlock>(plain.Presenter!.Child, exactMatch: false);
            Assert.Equal((TextAlignment.Center, TextWrapping.Wrap), (text.TextAlignment, text.TextWrapping));
            Assert.All([title, spine], own => Assert.Equal((TextAlignment.Start, TextWrapping.NoWrap), (own.TextAlignment, own.TextWrapping)));
        }, scale: 1, Dune);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public async Task TheShelfChecklistFits(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(Dune.Id);
            screen.Update();
            screen.Press("Shelves, None");

            _ = screen.View.VisibleButton("Save shelves");
            screen.AssertFits();
        }, scale, Dune);
    }
}
