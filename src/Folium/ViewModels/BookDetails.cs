using System.Globalization;
using Folium.Books;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One book in the words of the book screen.</summary>
/// <param name="Row">The title, author, status, colour and progress.</param>
public sealed record BookDetails(BookRow Row)
{
    private const string UNKNOWN = "Unknown";

    /// <summary>Creates the details of a book.</summary>
    /// <param name="book">The saved book.</param>
    /// <param name="shelves">The shelves of the library.</param>
    /// <exception cref="ArgumentNullException">The book is null.</exception>
    public static BookDetails Create(Book book, IReadOnlyList<Shelf>? shelves)
    {
        ArgumentNullException.ThrowIfNull(book);
        BookRow row = BookRow.Create(book, ReadingStatusText.Label(book.Status), shelves);
        return new(row)
        {
            ProgressText = row.Page is null ? "" : string.Create(CultureInfo.InvariantCulture, $"{row.PageText} of {book.PageCount}"),
            StartedText = DateText(book.StartedOn),
            FinishedText = DateText(book.FinishedOn),
            FinishedHeading = book.FinishedOn is null ? "Finished" : $"Finished {DateText(book.FinishedOn)}",
            PagesText = book.PageCount?.ToString(CultureInfo.InvariantCulture) ?? UNKNOWN,
            ShelvesText = row.HasShelves ? row.Shelves : "None",
            Description = book.Metadata?.Description ?? "",
            EditionText = Edition(book.Metadata),
            IsbnText = string.IsNullOrEmpty(book.Metadata?.Isbn) ? "" : $"ISBN {book.Metadata.Isbn}",
            SourceText = book.Metadata is null ? "Added by hand" : "From Open Library",
        };
    }

    /// <summary>The page and the page count. Empty for a percentage or a book that is not being read.</summary>
    public string ProgressText { get; private init; } = "";

    /// <summary>The label of the action that changes the progress.</summary>
    public string UpdateLabel => Row.UpdateLabel;

    /// <summary>The start date.</summary>
    public string StartedText { get; private init; } = "";

    /// <summary>The finish date.</summary>
    public string FinishedText { get; private init; } = "";

    /// <summary>The heading of a finished book, with the date when it is known.</summary>
    public string FinishedHeading { get; private init; } = "";

    /// <summary>The number of pages.</summary>
    public string PagesText { get; private init; } = "";

    /// <summary>The names of the shelves with this book.</summary>
    public string ShelvesText { get; private init; } = "";

    /// <summary>The description from the edition. Empty when there is none.</summary>
    public string Description { get; private init; } = "";

    /// <summary>The language, publisher, publication date and edition that are known.</summary>
    public string EditionText { get; private init; } = "";

    /// <summary>The ISBN. Empty when there is none.</summary>
    public string IsbnText { get; private init; } = "";

    /// <summary>Where the details come from.</summary>
    public string SourceText { get; private init; } = "";

    /// <summary>True for a book with a description, an edition or an ISBN.</summary>
    public bool HasAbout => Description.Length + EditionText.Length + IsbnText.Length > 0;

    /// <summary>True for a book that has a start date to show.</summary>
    public bool HasDates => !Row.IsToRead;

    /// <summary>A date in words, or Unknown.</summary>
    /// <param name="date">The date, or null.</param>
    internal static string DateText(ReadingDate? date)
    {
        return date?.Day?.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)
            ?? date?.Year.ToString(CultureInfo.InvariantCulture)
            ?? UNKNOWN;
    }

    private static string Edition(BookMetadata? metadata)
    {
        return metadata is null
            ? ""
            : string.Join(", ", LanguageName.All(metadata.Language)
                .Concat([metadata.Publisher, metadata.PublicationDate, metadata.Edition])
                .Where(part => !string.IsNullOrEmpty(part)));
    }
}
