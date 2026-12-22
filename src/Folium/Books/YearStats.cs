namespace Folium.Books;

/// <summary>The finished books of one calendar year. A book without a finish date is in no year.</summary>
public sealed record YearStats
{
    private const int MONTHS = 12;

    /// <summary>The number of books with a finish date in the year.</summary>
    public int Count { get; private init; }

    /// <summary>The books of each month, from January, in title order. A book with only a year is in no month.</summary>
    public IReadOnlyList<IReadOnlyList<Book>> Months { get; private init; } = [];

    /// <summary>The books with only a year, in title order.</summary>
    public IReadOnlyList<Book> WithoutMonth { get; private init; } = [];

    /// <summary>The sum of the known page counts.</summary>
    public long Pages { get; private init; }

    /// <summary>The number of books without a page count.</summary>
    public int WithoutPages { get; private init; }

    /// <summary>The book with the most pages, the first in title order for a tie. Null when no page count is known.</summary>
    public Book? Longest { get; private init; }

    /// <summary>Calculates the stats of a year.</summary>
    /// <param name="books">The saved books.</param>
    /// <param name="year">The calendar year.</param>
    public static YearStats Create(IReadOnlyList<Book> books, int year)
    {
        Book[] finished = [.. Finished(books).Where(book => book.FinishedOn?.Year == year)];
        Book[] measured = [.. finished.Where(book => book.PageCount is not null)];
        return new()
        {
            Count = finished.Length,
            Months = [.. Enumerable.Range(1, MONTHS).Select(month => finished.Where(book => book.FinishedOn!.Day?.Month == month).ToArray())],
            WithoutMonth = [.. finished.Where(book => book.FinishedOn!.Day is null)],
            Pages = measured.Sum(book => (long)book.PageCount!.Value),
            WithoutPages = finished.Length - measured.Length,
            Longest = measured.MaxBy(book => book.PageCount),
        };
    }

    /// <summary>The years that have something to show, newest first: this year, each year with a finished book and each year with a goal.</summary>
    /// <param name="books">The saved books.</param>
    /// <param name="goals">The goals, by calendar year.</param>
    /// <param name="thisYear">The current year.</param>
    public static IReadOnlyList<int> Years(IReadOnlyList<Book> books, IReadOnlyDictionary<int, int> goals, int thisYear)
    {
        ArgumentNullException.ThrowIfNull(goals);
        return [.. Finished(books).Where(book => book.FinishedOn is not null).Select(book => book.FinishedOn!.Year)
            .Concat(goals.Keys).Append(thisYear).Distinct().OrderDescending()];
    }

    /// <summary>The finished books without a finish date, in title order.</summary>
    /// <param name="books">The saved books.</param>
    public static IReadOnlyList<Book> Undated(IReadOnlyList<Book> books)
    {
        return [.. Finished(books).Where(book => book.FinishedOn is null)];
    }

    private static IReadOnlyList<Book> Finished(IReadOnlyList<Book> books)
    {
        return LibraryQuery.Apply(books, ReadingStatus.Finished, shelfId: null, query: "", sort: "title-asc");
    }
}
