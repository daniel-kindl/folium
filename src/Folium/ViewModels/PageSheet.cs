using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question how far the person is in a book.</summary>
public sealed class PageSheet : ObservableModel
{
    private const int FULL_PERCENT = 100;
    private readonly int _maximum;

    internal PageSheet(Book book)
    {
        BookId = book.Id;
        IsPercentage = book.PageCount is null;
        _maximum = book.PageCount ?? FULL_PERCENT;
        ValueText = Text(book.Progress ?? 0);
    }

    /// <summary>The question in the words of the sheet.</summary>
    public string Title => IsPercentage ? "How far are you?" : "What page are you on?";

    /// <summary>The label of the button that saves the answer.</summary>
    public string ConfirmLabel => IsPercentage ? "Save" : "Save page";

    /// <summary>True when the book has no page count, so the value is a percentage.</summary>
    public bool IsPercentage { get; }

    /// <summary>The page or the percentage in the field.</summary>
    public string ValueText
    {
        get;
        set
        {
            field = value ?? "";
            Error = "";
            Raise(nameof(ValueText), nameof(Error), nameof(Summary), nameof(OffersFinish));
        }
    }

    /// <summary>The percentage and the page count. Empty for a percentage or an invalid page.</summary>
    public string Summary => !IsPercentage && Value is int page
        ? string.Create(CultureInfo.InvariantCulture, $"{page * FULL_PERCENT / _maximum}% of {_maximum} pages")
        : "";

    /// <summary>True on the last page or at 100%.</summary>
    public bool OffersFinish => Value == _maximum;

    /// <summary>The message for a value that cannot be saved. Empty when there is none.</summary>
    public string Error { get; private set; } = "";

    internal Guid BookId { get; }

    internal int? Value => int.TryParse(ValueText, NumberStyles.None, CultureInfo.CurrentCulture, out int value) && value <= _maximum
        ? value
        : null;

    /// <summary>Changes the value and keeps it inside the book.</summary>
    /// <param name="change">The number of pages or percentage points to add.</param>
    public void Step(int change)
    {
        ValueText = Text(Math.Clamp((Value ?? 0) + change, 0, _maximum));
    }

    /// <summary>Goes one page or one percent forward.</summary>
    public void StepForward()
    {
        Step(1);
    }

    /// <summary>Goes one page or one percent back.</summary>
    public void StepBack()
    {
        Step(-1);
    }

    internal void Reject()
    {
        Error = string.Create(CultureInfo.InvariantCulture, $"Enter a {(IsPercentage ? "percentage" : "page")} from 0 to {_maximum}.");
        Raise(nameof(Error));
    }

    private static string Text(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }
}
