using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The finished books that had no date when the list opened. A book stays in the list after it gets a date.</summary>
public sealed class MissingDatesViewModel
{
    private readonly PersonalLibrary _library;

    internal MissingDatesViewModel(PersonalLibrary library, ReadingViewModel reading, int thisYear)
    {
        _library = library;
        Rows = [.. YearStats.Undated(library.Books).Select(book => new FinishDateRow(book, reading, thisYear))];
    }

    /// <summary>The books in title order.</summary>
    public IReadOnlyList<FinishDateRow> Rows { get; }

    /// <summary>Takes the saved dates.</summary>
    internal void Refresh()
    {
        Dictionary<Guid, Book> books = _library.Books.ToDictionary(book => book.Id);
        foreach (FinishDateRow row in Rows)
        {
            row.Use(books.GetValueOrDefault(row.Id)?.FinishedOn);
        }
    }
}
