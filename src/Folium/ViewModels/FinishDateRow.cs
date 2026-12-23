using System.Globalization;
using System.Windows.Input;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>One finished book in the list that adds finish dates.</summary>
public sealed class FinishDateRow : ObservableModel
{
    private readonly ReadingViewModel _reading;
    private readonly int _thisYear;
    private ReadingDate? _date;

    internal FinishDateRow(Book book, ReadingViewModel reading, int thisYear)
    {
        Id = book.Id;
        Title = book.Title;
        Author = book.Author;
        _reading = reading;
        _thisYear = thisYear;
    }

    /// <summary>Saves the current year, or removes it when it is selected.</summary>
    public ICommand ThisYearCommand => field ??= new RelayCommand(_ => Toggle(_thisYear), _ => true);

    /// <summary>Saves the year before, or removes it when it is selected.</summary>
    public ICommand LastYearCommand => field ??= new RelayCommand(_ => Toggle(_thisYear - 1), _ => true);

    /// <summary>Asks for another year.</summary>
    public ICommand OtherYearCommand => field ??= new RelayCommand(_ => _reading.EditFinish(Id, DateChoice.Year), _ => true);

    /// <summary>Asks for a day.</summary>
    public ICommand DayCommand => field ??= new RelayCommand(_ => _reading.EditFinish(Id, DateChoice.Day), _ => true);

    /// <summary>The title.</summary>
    public string Title { get; }

    /// <summary>The author.</summary>
    public string Author { get; }

    /// <summary>The current year.</summary>
    public string ThisYearLabel => Text(_thisYear);

    /// <summary>The year before the current one.</summary>
    public string LastYearLabel => Text(_thisYear - 1);

    /// <summary>The saved year when it is another one, else the words of the choice.</summary>
    public string OtherYearLabel => IsOtherYear ? BookDetails.DateText(_date) : "Other year";

    /// <summary>The saved day, else the words of the choice.</summary>
    public string DayLabel => IsDay ? BookDetails.DateText(_date) : "Date";

    /// <summary>True when the current year is saved.</summary>
    public bool IsThisYear => IsYear(_thisYear);

    /// <summary>True when the year before is saved.</summary>
    public bool IsLastYear => IsYear(_thisYear - 1);

    /// <summary>True when another year is saved.</summary>
    public bool IsOtherYear => _date is { Day: null } && !IsThisYear && !IsLastYear;

    /// <summary>True when a day is saved.</summary>
    public bool IsDay => _date?.Day is not null;

    /// <summary>The spoken name of the first choice. The list has the same choices for each book.</summary>
    public string ThisYearName => Name(ThisYearLabel, IsThisYear);

    /// <summary>The spoken name of the second choice.</summary>
    public string LastYearName => Name(LastYearLabel, IsLastYear);

    /// <summary>The spoken name of the choice of another year.</summary>
    public string OtherYearName => Name(OtherYearLabel, IsOtherYear);

    /// <summary>The spoken name of the choice of a day.</summary>
    public string DayName => Name(IsDay ? DayLabel : "Exact date", IsDay);

    /// <summary>The message for a year that the book cannot have. Empty when there is none.</summary>
    public string Error { get; private set; } = "";

    internal Guid Id { get; }

    /// <summary>Takes the saved date.</summary>
    /// <param name="date">The finish date, or null.</param>
    internal void Use(ReadingDate? date)
    {
        _date = date;
        Error = "";
        Raise(nameof(IsThisYear), nameof(IsLastYear), nameof(IsOtherYear), nameof(IsDay), nameof(OtherYearLabel), nameof(DayLabel),
            nameof(ThisYearName), nameof(LastYearName), nameof(OtherYearName), nameof(DayName), nameof(Error));
    }

    private void Toggle(int year)
    {
        Error = _reading.SetFinish(Id, IsYear(year) ? null : ReadingDate.ForYear(year));
        Raise(nameof(Error));
    }

    private bool IsYear(int year)
    {
        return _date is { Day: null } && _date.Year == year;
    }

    private string Name(string label, bool isSelected)
    {
        return isSelected ? $"{Title}, {label}, selected" : $"{Title}, {label}";
    }

    private static string Text(int year)
    {
        return year.ToString(CultureInfo.InvariantCulture);
    }
}
