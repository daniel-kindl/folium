using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question when the person finished a book.</summary>
public sealed class FinishSheet : ObservableModel
{
    private readonly DateOnly _today;

    internal FinishSheet(Guid bookId, DateOnly today)
    {
        BookId = bookId;
        _today = today;
        YearText = today.Year.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The selected answer.</summary>
    public FinishChoice Choice
    {
        get;
        set
        {
            field = value;
            SetError("");
            Raise(nameof(Choice));
        }
    }

    /// <summary>The chosen day. Null until the person chooses one.</summary>
    public DateOnly? Day
    {
        get;
        set
        {
            field = value;
            SetError("");
            Raise(nameof(Day));
        }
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

    internal bool TryRead(out ReadingDate? date)
    {
        date = null;
        switch (Choice)
        {
            case FinishChoice.Today:
                date = ReadingDate.ForDay(_today);
                return true;
            case FinishChoice.Yesterday:
                date = ReadingDate.ForDay(_today.AddDays(-1));
                return true;
            case FinishChoice.Day:
                return TryReadDay(out date);
            case FinishChoice.Year:
                return TryReadYear(out date);
            case FinishChoice.Unknown:
                return true;
            default:
                throw new InvalidOperationException("The finish answer is not a defined value.");
        }
    }

    internal void Reject(ReadingInputProblem problem)
    {
        SetError(problem == ReadingInputProblem.FinishBeforeStart ? "This is before the day you started." : "This date is in the future.");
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
