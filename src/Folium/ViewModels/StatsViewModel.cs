using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using Folium.Books;
using Folium.Storage;

namespace Folium.ViewModels;

/// <summary>The finished books of one year, against an optional goal.</summary>
public sealed class StatsViewModel : ObservableModel
{
    private const int FULL_PERCENT = 100;

    private readonly PersonalLibrary _library;
    private readonly ReadingViewModel _reading;
    private readonly TimeProvider _clock;
    private YearStats _stats = YearStats.Create([], year: 0);
    private int? _selected;

    /// <summary>Creates the stats of the current year.</summary>
    /// <param name="library">The library with the finish dates and the goals.</param>
    /// <param name="reading">Saves the dates that are added.</param>
    /// <param name="clock">The clock that gives the local date. Null uses the system clock.</param>
    internal StatsViewModel(PersonalLibrary library, ReadingViewModel reading, TimeProvider? clock = null)
    {
        _library = library;
        _reading = reading;
        _clock = clock ?? TimeProvider.System;
        Refresh();
    }

    /// <summary>Opens the question for the goal of the shown year.</summary>
    public ICommand OpenGoalCommand => field ??= Command(() => SetGoalSheet(new GoalSheet(Year, Goal)));

    /// <summary>Closes the question for the goal and saves nothing.</summary>
    public ICommand CloseGoalCommand => field ??= Command(() => _ = CloseGoal());

    /// <summary>Takes one book from the goal.</summary>
    public ICommand StepBackCommand => field ??= Command(() => GoalSheet?.Step(-1));

    /// <summary>Adds one book to the goal.</summary>
    public ICommand StepForwardCommand => field ??= Command(() => GoalSheet?.Step(1));

    /// <summary>Saves the goal.</summary>
    public ICommand SaveGoalCommand => field ??= Command(SaveGoal);

    /// <summary>Removes the goal of the shown year.</summary>
    public ICommand RemoveGoalCommand => field ??= Command(() => StoreGoal(books: null));

    /// <summary>The shown year.</summary>
    public int Year { get; private set; }

    /// <summary>The shown year as text.</summary>
    public string YearText => Number(Year);

    /// <summary>The years to choose from, newest first.</summary>
    public IReadOnlyList<YearChoice> Years { get; private set; } = [];

    /// <summary>True when there is more than one year.</summary>
    public bool HasYears => Years.Count > 1;

    /// <summary>True when a book was finished in the year.</summary>
    public bool HasBooks => _stats.Count > 0;

    /// <summary>The number of books with a finish date in the year.</summary>
    public string CountText => Number(_stats.Count);

    /// <summary>The words after the number.</summary>
    public string CountLabel => _stats.Count == 1 ? "book finished" : "books finished";

    /// <summary>The heading of a year without a finished book.</summary>
    public string EmptyText => IsPast ? $"Nothing finished in {YearText}" : $"Nothing finished in {YearText} yet";

    /// <summary>True when the year has a goal.</summary>
    public bool HasGoal => Goal is not null;

    /// <summary>The goal of the shown year in the words of the settings.</summary>
    public string GoalSetting => $"{(Goal is int goal ? LibraryText.CountNoun(goal) : "None")} in {YearText}";

    /// <summary>The distance to the goal. Empty without one.</summary>
    public string GoalText => Goal is int goal ? StatsText.Goal(_stats.Count, goal, IsPast) : "";

    /// <summary>The reached part of the goal, at most 100.</summary>
    public int GoalPercent => Goal is int goal ? Math.Min(FULL_PERCENT, _stats.Count * FULL_PERCENT / goal) : 0;

    /// <summary>The label of the button that sets the first goal.</summary>
    public string SetGoalLabel => $"Set a goal for {YearText}";

    /// <summary>True when a book of the year has a full date.</summary>
    public bool HasMonths => _stats.Count > _stats.WithoutMonth.Count;

    /// <summary>The twelve months of the chart.</summary>
    public IReadOnlyList<MonthColumn> Months => [.. _stats.Months.Select((books, index) => new MonthColumn(StatsText.MonthName(index)[..1],
        [.. books.Select(book => BookRow.Create(book, ReadingStatusText.Label(book.Status), shelves: null))], Highest: _stats.Months.Max(month => month.Count)))];

    /// <summary>The chart in words.</summary>
    public string MonthsText => StatsText.Months(_stats);

    /// <summary>The number and the titles of the books with only a year. Empty for none.</summary>
    public string WithoutMonthText => StatsText.YearOnly(_stats.WithoutMonth);

    /// <summary>True when a finished book of the year has a page count.</summary>
    public bool HasPages => _stats.Longest is not null;

    /// <summary>The sum of the page counts.</summary>
    public string PagesText => _stats.Pages.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The title of the longest book.</summary>
    public string LongestTitle => _stats.Longest?.Title ?? "";

    /// <summary>The length of the longest book.</summary>
    public string LongestLabel => string.Create(CultureInfo.InvariantCulture, $"longest, {_stats.Longest?.PageCount ?? 0:N0} {(_stats.Longest?.PageCount == 1 ? "page" : "pages")}");

    /// <summary>The number of books without a page count, when another book has one. Empty for none.</summary>
    public string WithoutPagesText => HasPages ? StatsText.Books(_stats.WithoutPages, "book has no page count", "books have no page count") : "";

    /// <summary>The number of finished books without a date. Empty for none.</summary>
    public string UndatedText { get; private set; } = "";

    /// <summary>The open question for the goal. Null when it is closed.</summary>
    public GoalSheet? GoalSheet { get; private set; }

    /// <summary>The list that adds finish dates. Null until it is opened.</summary>
    public MissingDatesViewModel? Dates { get; private set; }

    private int ThisYear => _clock.GetLocalNow().Year;

    private bool IsPast => Year < ThisYear;

    private int? Goal => _library.Goals.TryGetValue(Year, out int goal) ? goal : null;

    /// <summary>Shows a year. A year that is not one of the choices shows the current year.</summary>
    /// <param name="year">The calendar year. Null shows the current year.</param>
    public void Select(int? year)
    {
        _selected = year;
        Refresh();
    }

    /// <summary>Opens the list of the finished books that have no date now.</summary>
    internal void OpenDates()
    {
        Dates = new MissingDatesViewModel(_library, _reading, ThisYear);
        Raise(nameof(Dates));
    }

    /// <summary>Calculates again and keeps the shown year when it is still a choice.</summary>
    internal void Refresh()
    {
        IReadOnlyList<Book> books = _library.Books;
        IReadOnlyList<int> years = YearStats.Years(books, _library.Goals, ThisYear);
        _selected = _selected is int selected && years.Contains(selected) ? selected : null;
        Year = _selected ?? ThisYear;
        Years = [.. years.Select(year => new YearChoice(year, year == Year))];
        _stats = YearStats.Create(books, Year);
        UndatedText = StatsText.Books(YearStats.Undated(books).Count, "finished book has no date", "finished books have no date");
        Dates?.Refresh();
        Raise(nameof(Year), nameof(YearText), nameof(Years), nameof(HasYears), nameof(HasBooks), nameof(CountText), nameof(CountLabel), nameof(EmptyText),
            nameof(HasGoal), nameof(GoalSetting), nameof(GoalText), nameof(GoalPercent), nameof(SetGoalLabel), nameof(HasMonths), nameof(Months), nameof(MonthsText), nameof(WithoutMonthText),
            nameof(HasPages), nameof(PagesText), nameof(LongestTitle), nameof(LongestLabel), nameof(WithoutPagesText), nameof(UndatedText));
    }

    /// <summary>Closes the question for the goal. Returns false when it was not open.</summary>
    internal bool CloseGoal()
    {
        if (GoalSheet is null)
        {
            return false;
        }

        SetGoalSheet(sheet: null);
        return true;
    }

    private static RelayCommand Command(Action execute)
    {
        return new(_ => execute(), _ => true);
    }

    private static string Number(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private void SaveGoal()
    {
        if (GoalSheet?.Value is int books)
        {
            StoreGoal(books);
            return;
        }

        GoalSheet?.Reject();
    }

    private void StoreGoal(int? books)
    {
        if (GoalSheet is not GoalSheet sheet)
        {
            return;
        }

        try
        {
            _library.SetGoal(sheet.Year, books);
            _ = CloseGoal();
            Refresh();
        }
        catch (LibraryStoreException exception)
        {
            Trace.TraceError(exception.ToString());
            sheet.Fail();
        }
    }

    private void SetGoalSheet(GoalSheet? sheet)
    {
        GoalSheet = sheet;
        Raise(nameof(GoalSheet));
    }
}
