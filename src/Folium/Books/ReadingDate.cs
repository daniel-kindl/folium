using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace Folium.Books;

/// <summary>A full date, or only a year, on which a person started or finished a book.</summary>
public sealed record ReadingDate
{
    private const int MINIMUM_YEAR = 1900;
    private const string DAY_FORMAT = "yyyy-MM-dd";

    private ReadingDate(int year, DateOnly? day)
    {
        Year = year;
        Day = day;
    }

    /// <summary>The calendar year.</summary>
    public int Year { get; }

    /// <summary>The full date. Null when only the year is known.</summary>
    public DateOnly? Day { get; }

    /// <summary>Creates a date from a year.</summary>
    /// <param name="year">A year from 1900 to 9999.</param>
    /// <exception cref="ArgumentOutOfRangeException">The year is outside the range.</exception>
    public static ReadingDate ForYear(int year)
    {
        return IsValidYear(year)
            ? new(year, day: null)
            : throw new ArgumentOutOfRangeException(nameof(year), "The year must be from 1900 to 9999.");
    }

    /// <summary>Creates a full date.</summary>
    /// <param name="day">A day in 1900 or later.</param>
    /// <exception cref="ArgumentOutOfRangeException">The day is before 1900.</exception>
    public static ReadingDate ForDay(DateOnly day)
    {
        return IsValidYear(day.Year)
            ? new(day.Year, day)
            : throw new ArgumentOutOfRangeException(nameof(day), "The day must be in 1900 or later.");
    }

    /// <summary>Reads the stored text of a date: a year such as 2026, or a day such as 2026-02-14.</summary>
    /// <param name="text">The stored text.</param>
    /// <param name="date">The date. Null when the text is not valid.</param>
    public static bool TryParse(string? text, [NotNullWhen(true)] out ReadingDate? date)
    {
        date = null;
        if (DateOnly.TryParseExact(text, DAY_FORMAT, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day))
        {
            date = IsValidYear(day.Year) ? new(day.Year, day) : null;
        }
        else if (text?.Length == 4 && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int year))
        {
            date = IsValidYear(year) ? new(year, day: null) : null;
        }

        return date is not null;
    }

    /// <summary>True when the date is certainly after the given day.</summary>
    /// <param name="today">The day to compare with.</param>
    public bool IsAfter(DateOnly today)
    {
        return Day is DateOnly day ? day > today : Year > today.Year;
    }

    /// <summary>True when a book that was started on the given date can be finished on this date.</summary>
    /// <param name="start">The start date.</param>
    /// <exception cref="ArgumentNullException">The start date is null.</exception>
    public bool CanFollow(ReadingDate start)
    {
        ArgumentNullException.ThrowIfNull(start);
        return Day is DateOnly finishDay && start.Day is DateOnly startDay ? finishDay >= startDay : Year >= start.Year;
    }

    /// <summary>The stored text of the date.</summary>
    public override string ToString()
    {
        return Day?.ToString(DAY_FORMAT, CultureInfo.InvariantCulture) ?? Year.ToString(CultureInfo.InvariantCulture);
    }

    internal static bool IsValidYear(int year)
    {
        return year is >= MINIMUM_YEAR and <= 9999;
    }
}
