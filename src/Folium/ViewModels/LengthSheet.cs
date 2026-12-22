using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question how many pages a book has.</summary>
public sealed class LengthSheet : ObservableModel
{
    internal LengthSheet(Book book)
    {
        BookId = book.Id;
        ValueText = PageCountText.Write(book.PageCount);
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
        return PageCountText.TryRead(ValueText, out pageCount);
    }

    internal void Reject()
    {
        SetError(PageCountText.ERROR);
    }

    private void SetError(string message)
    {
        Error = message;
        Raise(nameof(Error));
    }
}
