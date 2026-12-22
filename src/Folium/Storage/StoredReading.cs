using Folium.Books;

namespace Folium.Storage;

/// <summary>The reading values that the library file and the backup store for each book.</summary>
internal abstract class StoredReading
{
    public int? PageCount { get; set; }

    public int? Progress { get; set; }

    public string? StartedOn { get; set; }

    public string? FinishedOn { get; set; }

    /// <summary>Copies the reading values of a book. Returns false when they break a stored rule.</summary>
    /// <param name="book">The book to store.</param>
    internal bool TryTake(Book book)
    {
        PageCount = book.PageCount;
        Progress = book.Progress;
        StartedOn = book.StartedOn?.ToString();
        FinishedOn = book.FinishedOn?.ToString();
        return ReadingRules.IsStorable(book);
    }

    /// <summary>Adds the reading values to a book. Returns false when they break a stored rule.</summary>
    /// <param name="book">The book without reading values. It gets the stored values.</param>
    internal bool TryApply(ref Book book)
    {
        if (!TryDate(StartedOn, out ReadingDate? startedOn) || !TryDate(FinishedOn, out ReadingDate? finishedOn))
        {
            return false;
        }

        book = book with { PageCount = PageCount, Progress = Progress, StartedOn = startedOn, FinishedOn = finishedOn };
        return ReadingRules.IsStorable(book);
    }

    private static bool TryDate(string? text, out ReadingDate? date)
    {
        date = null;
        return text is null || ReadingDate.TryParse(text, out date);
    }
}
