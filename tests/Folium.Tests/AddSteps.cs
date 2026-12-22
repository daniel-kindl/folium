using Folium.ViewModels;

namespace Folium.Tests;

/// <summary>The steps that find and add a book, for tests that need one.</summary>
internal static class AddSteps
{
    /// <summary>Opens Add by hand and enters the text without a save.</summary>
    /// <param name="library">The library on the screen.</param>
    /// <param name="title">The title to enter.</param>
    /// <param name="author">The author to enter.</param>
    public static AddBookViewModel StartByHand(this LibraryViewModel library, string title, string author)
    {
        library.AddByHandCommand.Execute(parameter: null);
        AddBookViewModel book = Assert.IsType<AddBookViewModel>(library.Add.Book);
        (book.Title, book.Author) = (title, author);
        return book;
    }

    /// <summary>Adds a book by hand.</summary>
    /// <param name="library">The library on the screen.</param>
    /// <param name="title">The title to enter.</param>
    /// <param name="author">The author to enter.</param>
    public static void AddByHand(this LibraryViewModel library, string title, string author)
    {
        library.StartByHand(title, author).SaveCommand.Execute(parameter: null);
    }

    /// <summary>Searches for Dune and gives the only result.</summary>
    /// <param name="library">The library on the screen.</param>
    public static async Task<SearchResult> FindResultAsync(this LibraryViewModel library)
    {
        library.FindOrAddCommand.Execute(parameter: null);
        library.Add.Find.Query = "Dune";
        await library.Add.Find.SearchAsync().ConfigureAwait(true);
        return Assert.Single(library.Add.Find.Results);
    }

    /// <summary>Searches for Dune and opens the only result.</summary>
    /// <param name="library">The library on the screen.</param>
    public static async Task<AddBookViewModel> ChooseResultAsync(this LibraryViewModel library)
    {
        library.Add.AddResultCommand.Execute(await library.FindResultAsync().ConfigureAwait(true));
        return Assert.IsType<AddBookViewModel>(library.Add.Book);
    }
}
