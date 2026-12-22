using System.Globalization;
using Folium.Books;
using Folium.Views;

namespace Folium.ViewModels;

/// <summary>One book on the library list.</summary>
/// <param name="Id">The identifier of the saved book.</param>
/// <param name="Title">The title of the saved book.</param>
/// <param name="Author">The author of the saved book.</param>
/// <param name="Status">The reading status in the words shown on the list.</param>
public sealed record BookRow(Guid Id, string Title, string Author, string Status)
{
    /// <summary>Builds the row for a saved book.</summary>
    /// <param name="book">The saved book.</param>
    /// <param name="status">The reading status in the words shown on the list.</param>
    /// <param name="shelves">The shelves of the library, in shelf order. Null means no shelf names.</param>
    public static BookRow Create(Book book, string status, IReadOnlyList<Shelf>? shelves)
    {
        ArgumentNullException.ThrowIfNull(book);
        return new(book.Id, book.Title, book.Author, status)
        {
            ReadingStatus = book.Status,
            Shelves = string.Join(", ", (shelves ?? []).Where(shelf => book.ShelfIds.Contains(shelf.Id)).Select(shelf => shelf.Name)),
            Colour = Spine.Colour(book.Id),
            PageCount = book.PageCount,
            ProgressPercent = book.ProgressPercent,
            Page = book.PageCount is null ? null : book.Progress,
            Tone = CoverPlaceholder.Tone(book.Id),
            Initial = CoverPlaceholder.Initial(book.Title),
            HasCover = book.Metadata?.Cover.IsEmpty == false,
            Cover = book.Metadata?.Cover ?? ReadOnlyMemory<byte>.Empty,
        };
    }

    /// <summary>The reading status value. The view uses it to choose the status icon and color.</summary>
    public ReadingStatus ReadingStatus { get; init; } = ReadingStatus.ToRead;

    /// <summary>True when the book is marked to read.</summary>
    public bool IsToRead => ReadingStatus == ReadingStatus.ToRead;

    /// <summary>True when the book is being read.</summary>
    public bool IsReading => ReadingStatus == ReadingStatus.Reading;

    /// <summary>True when the book is finished.</summary>
    public bool IsFinished => ReadingStatus == ReadingStatus.Finished;

    /// <summary>The names of the shelves that hold the book, in shelf order. Empty when the book is on no shelf.</summary>
    public string Shelves { get; init; } = "";

    /// <summary>True when the book is on at least one shelf.</summary>
    public bool HasShelves => Shelves.Length > 0;

    /// <summary>The placeholder tone name.</summary>
    public string Tone { get; init; } = "stone";

    /// <summary>The letter shown on a narrow placeholder.</summary>
    public string Initial { get; init; } = "";

    /// <summary>True when the row has a saved cover.</summary>
    public bool HasCover { get; init; }

    /// <summary>The saved cover bytes. Empty when the book has no saved cover.</summary>
    public ReadOnlyMemory<byte> Cover { get; init; }

    /// <summary>The spine colour name.</summary>
    public string Colour { get; init; } = "slate";

    /// <summary>The page count. Null when it is not known.</summary>
    public int? PageCount { get; init; }

    /// <summary>The current page. Null when the book has no page count or is not being read.</summary>
    public int? Page { get; init; }

    /// <summary>The whole percentage that the person has read.</summary>
    public int ProgressPercent { get; init; }

    /// <summary>The percentage in the words shown on a large spine.</summary>
    public string PercentText => string.Create(CultureInfo.InvariantCulture, $"{ProgressPercent}%");

    /// <summary>The current page in the words shown on a large spine. Empty when the book has no page.</summary>
    public string PageText => Page is int page ? string.Create(CultureInfo.InvariantCulture, $"page {page}") : "";

    /// <summary>The percentage and, when it is known, the page.</summary>
    public string ProgressText => Page is null ? PercentText : $"{PercentText}, {PageText}";

    /// <summary>The spoken name of the row: title, author, status, and the progress of a book that is being read.</summary>
    public string AccessibleName => string.Join(", ", SpokenParts());

    private IEnumerable<string> SpokenParts()
    {
        yield return Title;
        yield return Author;
        yield return Status;
        if (IsReading)
        {
            yield return PercentText;
            if (Page is not null)
            {
                yield return string.Create(CultureInfo.InvariantCulture, $"{PageText} of {PageCount}");
            }
        }
    }
}
