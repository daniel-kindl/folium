using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The words that the stats screen builds from the numbers.</summary>
internal static class StatsText
{
    /// <summary>The distance to the goal.</summary>
    /// <param name="count">The number of finished books.</param>
    /// <param name="goal">The goal.</param>
    /// <param name="isPast">True when the year is over.</param>
    internal static string Goal(int count, int goal, bool isPast)
    {
        return (goal - count) switch
        {
            0 => Text($"You reached your goal of {goal}"),
            < 0 => Text($"{count - goal} more than your goal of {goal}"),
            _ when isPast => Text($"{goal - count} fewer than your goal of {goal}"),
            _ => Text($"{goal - count} more to reach your goal of {goal}"),
        };
    }

    /// <summary>The number of books that miss a detail. Empty for none.</summary>
    /// <param name="count">The number of books.</param>
    /// <param name="one">The words after the number for one book.</param>
    /// <param name="many">The words after the number for more books.</param>
    internal static string Books(int count, string one, string many)
    {
        return count == 0 ? "" : Text($"{count} {(count == 1 ? one : many)}");
    }

    /// <summary>The books that the chart cannot show. Empty for none.</summary>
    /// <param name="books">The books with only a year.</param>
    internal static string YearOnly(IReadOnlyList<Book> books)
    {
        string count = Books(books.Count, "book has only a year", "books have only a year");
        return count.Length == 0 ? "" : $"{count}: {string.Join(", ", books.Select(book => book.Title))}";
    }

    /// <summary>The chart in words, with each month and its number of books.</summary>
    /// <param name="stats">The stats of the year.</param>
    internal static string Months(YearStats stats)
    {
        IEnumerable<string> months = stats.Months.Select((books, index) => Text($"{MonthName(index)} {books.Count}"));
        return $"Finished by month: {string.Join(", ", months)}";
    }

    /// <summary>The English name of a month, as the rest of the app.</summary>
    /// <param name="index">The month, from 0.</param>
    internal static string MonthName(int index)
    {
        return CultureInfo.InvariantCulture.DateTimeFormat.MonthNames[index];
    }

    private static string Text(FormattableString text)
    {
        return text.ToString(CultureInfo.InvariantCulture);
    }
}
