using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question how many pages a book has.</summary>
public sealed class LengthSheet : ObservableModel
{
    internal LengthSheet(Book book)
    {
        BookId = book.Id;
        ValueText = book.PageCount?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>The entered number of pages. Empty when it is not known.</summary>
    public string ValueText
    {
        get;
        set
        {
            field = value ?? "";
            SetError("");
            Raise(nameof(ValueText));
        }
    }

    /// <summary>The message for an invalid number. Empty when there is none.</summary>
    public string Error { get; private set; } = "";

    internal Guid BookId { get; }

    internal bool TryRead(out int? pageCount)
    {
        string text = ValueText.Trim();
        bool isNumber = int.TryParse(text, NumberStyles.None, CultureInfo.CurrentCulture, out int pages);
        pageCount = isNumber ? pages : null;
        return isNumber || text.Length == 0;
    }

    internal void Reject()
    {
        SetError("Enter a number from 1 to 99999.");
    }

    private void SetError(string message)
    {
        Error = message;
        Raise(nameof(Error));
    }
}
