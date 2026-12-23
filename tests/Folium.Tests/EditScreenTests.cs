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
