using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question when the person started or finished a book.</summary>
public sealed class DateSheet : ObservableModel
{
    private readonly DateOnly _today;

    internal DateSheet(Guid bookId, DateOnly today)
    {
        BookId = bookId;
        _today = today;
        YearText = today.Year.ToString(CultureInfo.InvariantCulture);
    }

    internal DateSheet(Guid bookId, DateOnly today, DateQuestion question, ReadingDate? saved) : this(bookId, today)
    {
        Question = question;
        Choice = (saved, saved?.Day) switch
        {
            (null, _) => DateChoice.Unknown,
            (_, null) => DateChoice.Year,
            _ => DateChoice.Day,
        };
        Day = saved?.Day;
        YearText = (saved?.Year ?? today.Year).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The question in the words of the sheet.</summary>
    public string Title => Question == DateQuestion.Started ? "When did you start?" : "When did you finish?";

    /// <summary>The label of the button that saves the answer.</summary>
    public string ConfirmLabel => Question == DateQuestion.Finish ? "Finish book" : "Save date";

    /// <summary>The reason for the question.</summary>
    public DateQuestion Question { get; }

    /// <summary>The selected answer.</summary>
    public DateChoice Choice
    {
        get;
        set
        {
            field = value;
            SetError("");
            Raise(nameof(Choice), nameof(AsksForDay), nameof(AsksForYear));
        }
    }

    /// <summary>True when the person must choose a day.</summary>
    public bool AsksForDay => Choice == DateChoice.Day;

    /// <summary>True when the person must enter a year.</summary>
    public bool AsksForYear => Choice == DateChoice.Year;

    /// <summary>The chosen day. Null until the person chooses one.</summary>
    public DateOnly? Day
    {
        get;
        set
        {
            field = value;
            SetError("");
            Raise(nameof(Day), nameof(PickedDay));
        }
    }

    /// <summary>The chosen day in the type of the date picker.</summary>
    public DateTimeOffset? PickedDay
    {
        get => Day is DateOnly day ? new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue)) : null;
        set => Day = value is DateTimeOffset picked ? DateOnly.FromDateTime(picked.DateTime) : null;
    }

    /// <summary>The year in the field.</summary>
    public string YearText
    {
        get;
        set
        {
            field = value ?? "";
            SetError("");
            Raise(nameof(YearText));
        }
    }

    /// <summary>The message for an answer that cannot be saved. Empty when there is none.</summary>
    public string Error { get; private set; } = "";

    internal Guid BookId { get; }

    /// <summary>Selects an answer.</summary>
    /// <param name="choice">The <see cref="DateChoice"/> to select. Another value is ignored.</param>
    public void Choose(object? choice)
    {
        if (choice is DateChoice selected)
        {
            Choice = selected;
        }
    }

    internal bool TryRead(out ReadingDate? date)
    {
        date = null;
        switch (Choice)
        {
            case DateChoice.Today:
                date = ReadingDate.ForDay(_today);
                return true;
            case DateChoice.Yesterday:
                date = ReadingDate.ForDay(_today.AddDays(-1));
                return true;
            case DateChoice.Day:
                return TryReadDay(out date);
            case DateChoice.Year:
                return TryReadYear(out date);
            case DateChoice.Unknown:
                return true;
            default:
                throw new InvalidOperationException("The finish answer is not a defined value.");
        }
    }

    internal void Reject(ReadingInputProblem problem)
    {
        SetError(Describe(problem, Question));
    }

    /// <summary>Tells the person why a date cannot be saved.</summary>
    /// <param name="problem">The reason.</param>
    /// <param name="question">The date that the person entered.</param>
    internal static string Describe(ReadingInputProblem problem, DateQuestion question)
    {
        return (problem, question) switch
        {
            (ReadingInputProblem.FinishBeforeStart, DateQuestion.Started) => "This is after the day you finished.",
            (ReadingInputProblem.FinishBeforeStart, _) => "This is before the day you started.",
            _ => "This date is in the future.",
        };
    }

    private bool TryReadDay(out ReadingDate? date)
    {
        date = Day is DateOnly day && ReadingDate.IsValidYear(day.Year) ? ReadingDate.ForDay(day) : null;
        SetError(date is null ? "Choose a date." : "");
        return date is not null;
    }

    private bool TryReadYear(out ReadingDate? date)
    {
        date = int.TryParse(YearText, NumberStyles.None, CultureInfo.CurrentCulture, out int year) && ReadingDate.IsValidYear(year)
            ? ReadingDate.ForYear(year)
            : null;
        SetError(date is null ? string.Create(CultureInfo.InvariantCulture, $"Enter a year from 1900 to {_today.Year}.") : "");
        return date is not null;
    }

    private void SetError(string message)
    {
        Error = message;
        Raise(nameof(Error));
    }
}
