using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Folium.Books;
using Folium.ViewModels;
using Folium.Views;

namespace Folium.Tests;

[Collection("Avalonia UI")]
public sealed class StackBookTests
{
    private static readonly string[] PickerButtons = ["Use this date", "Cancel"];
    private static readonly Guid BookId = Guid.NewGuid();
    private static readonly Book Reading = new(BookId, "Dune", "Frank Herbert", ReadingStatus.Reading)
    {
        PageCount = 600,
        Progress = 150,
        StartedOn = ReadingDate.ForDay(new DateOnly(2026, 12, 2)),
    };

    [Fact]
    public async Task DeleteBookInTheMenuAsksBeforeItDeletes()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(screen.Library.Books[0].Id);
            screen.Update();
            screen.Press("More options");
            screen.PressInMenu("Delete book");

            Assert.True(screen.Library.ShowConfirm);
            _ = Assert.Single(screen.Library.Books);

            screen.PressInMenu("Delete book");

            Assert.Empty(screen.Library.Books);
        }, scale: 1, new Book(Guid.NewGuid(), "Emma", "Jane Austen", ReadingStatus.Reading));
    }

    [Fact]
    public async Task ThePageIsUpdatedFromTheBookScreen()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            Assert.Contains("page 150 of 600", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Update page");
            screen.Press("One more");
            screen.View.Named<TextBox>("PageInput").Text = "300";
            screen.Press("Save page");

            Assert.Contains("50%", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.Contains("page 300 of 600", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.True(screen.Library.ShowDetails);
        }, scale: 1, Reading);
    }

    [Fact]
    public async Task ABookToReadStartsWithOneTapAndShowsNoDates()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            Assert.DoesNotContain("Started", screen.View.VisibleText(), StringComparer.Ordinal);
            Assert.False(screen.View.Named<LocalCover>("SavedCover").IsEffectivelyVisible);

            screen.Press("Start reading");

            _ = screen.View.VisibleButton("Started, 22 December 2026");
            screen.Press("Status, Reading");
            screen.Choose("To read");

            _ = screen.View.VisibleButton("Status, To read");
        }, scale: 1, new Book(BookId, "Dune", "Frank Herbert"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task BothDatesOfAFinishedBookCanBeEditedAndCleared(double scale)
    {
        Book finished = Reading with { Status = ReadingStatus.Finished, Progress = null, FinishedOn = ReadingDate.ForYear(2026) };

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            Assert.Contains("Finished 2026", screen.View.VisibleText(), StringComparer.Ordinal);

            screen.Press("Finished, 2026");
            screen.Press("Yesterday");
            screen.Press("Save date");
            screen.Press("Started, 2 December 2026");
            screen.Press("I don’t know");
            screen.Press("Save date");

            _ = screen.View.VisibleButton("Finished, 21 December 2026");
            _ = screen.View.VisibleButton("Started, Unknown");
        }, scale, finished);
    }

    [Theory]
    [InlineData(ReadingStatus.Reading, "Started, 2 December 2026", "Today", "Started, 22 December 2026")]
    [InlineData(ReadingStatus.Reading, "Started, 2 December 2026", "I don’t know", "Started, Unknown")]
    [InlineData(ReadingStatus.Finished, "Started, 2 December 2026", "Only the year", "Started, 2026")]
    [InlineData(ReadingStatus.Finished, "Started, 2 December 2026", "I don’t know", "Started, Unknown")]
    [InlineData(ReadingStatus.Finished, "Finished, 20 December 2026", "Today", "Finished, 22 December 2026")]
    [InlineData(ReadingStatus.Finished, "Finished, 20 December 2026", "I don’t know", "Finished, Unknown")]
    public async Task EachAllowedDateCanBeEditedAndCleared(ReadingStatus status, string date, string answer, string expected)
    {
        Book book = status == ReadingStatus.Reading
            ? Reading
            : Reading with { Status = status, Progress = null, FinishedOn = ReadingDate.ForDay(new DateOnly(2026, 12, 20)) };

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();

            screen.Press(date);
            screen.Press(answer);
            screen.Press("Save date");

            _ = screen.View.VisibleButton(expected);
        }, scale: 1, book);
    }

    [Fact]
    public async Task TheDatePickerNamesItsButtons()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            screen.Press("Started, 2 December 2026");
            screen.Press("Pick a date");

            string?[] names = screen.OpenPicker(screen.View.GetVisualDescendants().OfType<DatePicker>().Single());

            Assert.Equal(PickerButtons, names, StringComparer.Ordinal);
        }, scale: 1, Reading);
    }

    [Fact]
    public async Task TheDatePickerStartsAtTheFirstYearThatFoliumAccepts()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            screen.Press("Started, 2 December 2026");
            screen.Press("Pick a date");

            DatePicker picker = screen.View.GetVisualDescendants().OfType<DatePicker>().Single();

            Assert.Equal(new DateOnly(1900, 1, 1), DateOnly.FromDateTime(picker.MinYear.DateTime));
        }, scale: 1, Reading);
    }

    [Fact]
    public async Task ThePageCountIsEditedFromItsRow()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();

            screen.Press("Pages, 600");
            screen.View.Named<TextBox>("LengthInput").Text = "";
            screen.Press("Save pages");

            _ = screen.View.VisibleButton("Pages, Unknown");
            Assert.Equal("25%", screen.Library.SelectedBook!.Row.PercentText);
        }, scale: 1, Reading);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheSheetButtonsShowTheirWholeText(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Library.Reading!.OpenPage(BookId);
            screen.Update();

            string[] labels = ["Cancel", "Save page"];
            Assert.All(labels, label =>
            {
                Button button = screen.View.GetVisualDescendants().OfType<Button>().Single(item => item.IsEffectivelyVisible && Equals(item.Content, label));
                TextBlock text = button.GetVisualDescendants().OfType<TextBlock>().Single();
                Assert.True(text.TextLayout.WidthIncludingTrailingWhitespace <= button.Bounds.Width - 32, label);
                Assert.True(button.Bounds.Height >= 48, label);
            });
        }, scale, Reading);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task TheKeyboardDoesNotCoverTheQuestion(double scale)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Library.Reading!.OpenPage(BookId);
            Thickness systemBars = new(0, 24, 0, 48);
            screen.View.Padding = systemBars;
            screen.Update();
            double bottom = screen.BoundsOf(screen.View.VisibleButton("Save page")).Bottom;
            TextBox page = screen.View.Named<TextBox>("PageInput");
            Assert.True(page.Focus());

            screen.View.Keyboard.Leave(new Rect(0, 450, 360, 350));
            screen.Update();

            Assert.True(screen.BoundsOf(screen.View.VisibleButton("Save page")).Bottom <= 450);
            Assert.True(screen.BoundsOf(page).Bottom <= 450);
            screen.View.Keyboard.Leave(default);
            screen.Update();
            Assert.Equal((systemBars, bottom), (screen.View.Padding, screen.BoundsOf(screen.View.VisibleButton("Save page")).Bottom));
        }, scale, Reading);
    }

    [Fact]
    public async Task ABookWithoutAPageCountUpdatesItsProgress()
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();

            screen.Press("Update progress");

            Assert.True(screen.Library.Reading!.HasSheet);
        }, scale: 1, Reading with { PageCount = null, Progress = 40 });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task ButtonsOnTheBookAndItsQuestionsHaveSpaceBetweenThem(double scale)
    {
        Book finished = Reading with { Status = ReadingStatus.Finished, Progress = null };

        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            Assert.Empty(screen.View.CrowdedButtons());
            screen.Press("Finished, Unknown");
            Assert.Empty(screen.View.CrowdedButtons());
            Assert.Empty(screen.View.CutText());
        }, scale, finished);
    }

    [Fact]
    public void UndoStaysWhenTheOpenTabIsSelectedAgain()
    {
        LibraryViewModel library = StackScreen.Open(Reading);
        library.ChangeStatus(BookId, ReadingStatus.ToRead);

        library.SelectLibraryCommand.Execute(parameter: null);
        Assert.True(library.Reading!.HasUndo);

        library.ShowStatsCommand.Execute(parameter: null);
        Assert.False(library.Reading.HasUndo);
    }

    [Theory]
    [InlineData("Pages, 600", "LengthInput", "100000", "Save pages")]
    [InlineData("Update page", "PageInput", "100000", "Save page")]
    [InlineData("Started, 2 December 2026", "YearInput", "20261", "Save date")]
    public async Task ATypedNumberThatIsTooLongIsRejectedAndNotShortened(string open, string field, string typed, string save)
    {
        await StackScreen.ShowAsync(screen =>
        {
            screen.Library.OpenCommand.Execute(BookId);
            screen.Update();
            Book before = Assert.Single(screen.Library.Books);
            screen.Press(open);
            screen.Library.Reading!.ChooseDateCommand.Execute(DateChoice.Year);
            screen.Update();

            screen.Type(field, typed);
            screen.Press(save);

            Assert.Equal(typed, screen.View.Named<TextBox>(field).Text);
            Assert.True(screen.Library.Reading.HasSheet);
            Assert.Equal(before, Assert.Single(screen.Library.Books));
        }, scale: 1, Reading);
    }

    [Fact]
    public void BackClosesTheQuestionBeforeTheBook()
    {
        LibraryViewModel library = StackScreen.Open(Reading);
        library.OpenCommand.Execute(BookId);
        library.Reading!.OpenPage(BookId);

        Assert.True(library.GoBack());

        Assert.Equal((false, true), (library.Reading.HasSheet, library.ShowDetails));
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
    }

    [Fact]
    public void UndoEndsOnAnotherScreenAndAfterAShelfChange()
    {
        LibraryViewModel library = StackScreen.Open(Reading);
        library.ChangeStatus(BookId, ReadingStatus.ToRead);
        Assert.True(library.Reading!.HasUndo);

        library.OpenCommand.Execute(BookId);
        Assert.False(library.Reading.HasUndo);

        library = StackScreen.Open(Reading);
        library.OpenCommand.Execute(BookId);
        library.SetStatusCommand.Execute("to-read");
        Assert.True(library.Reading!.HasUndo);
        library.OpenShelfChecklistCommand.Execute(parameter: null);
        library.ShelfState!.ToggleMembershipCommand.Execute(StackScreen.ShelfId);
        library.ShelfState.SaveMembershipCommand.Execute(parameter: null);

        Assert.False(library.Reading.HasUndo);
        Assert.Equal("Favourites", library.SelectedBook!.ShelvesText);
    }

    [Fact]
    public void TheDetailsNameTheEditionAndTheSource()
    {
        BookMetadata metadata = new("/works/OL1W", "/books/OL1M", "Ace Books", "1990", "9780441172719", "", "eng", "A desert planet.", CoverId: null, ReadOnlyMemory<byte>.Empty);

        BookDetails imported = BookDetails.Create(Reading with { Metadata = metadata }, shelves: null);
        BookDetails byHand = BookDetails.Create(new Book(BookId, "Dune", "Frank Herbert", ReadingStatus.Finished), shelves: null);

        Assert.Equal(("English, Ace Books, 1990", "ISBN 9780441172719", "From Open Library"), (imported.EditionText, imported.IsbnText, imported.SourceText));
        Assert.Equal(("", "", "Added by hand", "Finished", "None"), (byHand.EditionText, byHand.IsbnText, byHand.SourceText, byHand.FinishedHeading, byHand.ShelvesText));
        Assert.Equal((true, false), (imported.HasAbout, byHand.HasAbout));
    }

    [Fact]
    public void StatsCountTheBooksFinishedThisYear()
    {
        Book finished = new(Guid.NewGuid(), "Emma", "Jane Austen", ReadingStatus.Finished);
        LibraryViewModel library = StackScreen.Open(
            finished with { FinishedOn = ReadingDate.ForDay(new DateOnly(2026, 1, 1)) },
            finished with { Id = Guid.NewGuid(), FinishedOn = ReadingDate.ForYear(2025) },
            finished with { Id = Guid.NewGuid() },
            Reading);

        library.ShowStatsCommand.Execute(parameter: null);
        Assert.Equal(("2026", "1", "book finished"), (library.Stats!.YearText, library.Stats.CountText, library.Stats.CountLabel));

        library.SelectLibraryCommand.Execute(parameter: null);
        library.ChangeStatus(BookId, ReadingStatus.Finished);
        library.Reading!.ConfirmDate();
        library.ShowStatsCommand.Execute(parameter: null);

        Assert.Equal(("2", "books finished"), (library.Stats.CountText, library.Stats.CountLabel));
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
    }
}
