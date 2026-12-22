using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The number of books that were finished in the current year.</summary>
/// <param name="library">The library with the finish dates.</param>
/// <param name="clock">The clock that gives the local date. Null uses the system clock.</param>
public sealed class StatsViewModel(PersonalLibrary library, TimeProvider? clock = null) : ObservableModel
{
    private readonly PersonalLibrary _library = library ?? throw new ArgumentNullException(nameof(library));
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;

    /// <summary>The shown year.</summary>
    public string YearText { get; private set; } = "";

    /// <summary>The number of books with a finish date in the year.</summary>
    public string CountText { get; private set; } = "";

    /// <summary>The words after the number.</summary>
    public string CountLabel { get; private set; } = "";

    /// <summary>Counts again for the year of the current local date.</summary>
    public void Refresh()
    {
        int year = _clock.GetLocalNow().Year;
        int count = _library.Books.Count(book => book.FinishedOn?.Year == year);
        YearText = year.ToString(CultureInfo.InvariantCulture);
        CountText = count.ToString(CultureInfo.InvariantCulture);
        CountLabel = count == 1 ? "book finished" : "books finished";
        Raise(nameof(YearText), nameof(CountText), nameof(CountLabel));
    }
}
