using System.Globalization;
using Folium.Books;
using Folium.Storage;

namespace Folium.ViewModels;

/// <summary>The question whether a backup replaces the library on the phone.</summary>
public sealed class RestoreQuestion : ObservableModel
{
    private const int SHOWN_BOOKS = 5;

    /// <summary>Compares a backup with the library on the phone.</summary>
    /// <param name="content">The backup.</param>
    /// <param name="current">The library on the phone. Null when Folium cannot open it.</param>
    /// <param name="clock">The clock that gives the local time zone.</param>
    internal RestoreQuestion(LibraryBackupContent content, LibrarySnapshot? current, TimeProvider clock)
    {
        Backup = content.Library;
        Message = Describe(current);
        string shelves = LibraryText.ShelfCountNoun(Backup.Shelves.Count);
        DetailText = content.ExportedAt is DateTimeOffset time
            ? $"{shelves}, exported {TimeZoneInfo.ConvertTime(time, clock.LocalTimeZone).ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}"
            : shelves;
    }

    /// <summary>The effect of a restore on the library on the phone.</summary>
    public string Message { get; }

    /// <summary>The number of books in the backup.</summary>
    public string CountText => LibraryText.CountNoun(Backup.Books.Count);

    /// <summary>The number of shelves in the backup, and the day of the export when the backup has it.</summary>
    public string DetailText { get; }

    /// <summary>The first books of the backup.</summary>
    public IReadOnlyList<BookRow> Books => [.. Sorted.Take(SHOWN_BOOKS).Select(book => BookRow.Create(book, ReadingStatusText.Label(book.Status), shelves: null))];

    /// <summary>The number of books that are not shown. Empty for none.</summary>
    public string MoreText => Backup.Books.Count > SHOWN_BOOKS ? string.Create(CultureInfo.InvariantCulture, $"and {Backup.Books.Count - SHOWN_BOOKS} more") : "";

    /// <summary>The name of the backup file. A blank name uses "Backup file".</summary>
    public string FileName
    {
        get;
        internal set
        {
            field = string.IsNullOrWhiteSpace(value) ? "Backup file" : value.Trim();
            Raise(nameof(FileName));
        }
    } = "Backup file";

    /// <summary>The library in the backup.</summary>
    internal LibrarySnapshot Backup { get; }

    private IReadOnlyList<Book> Sorted => LibraryQuery.Apply(Backup.Books, status: null, shelfId: null, query: "", sort: "title-asc");

    private static string Describe(LibrarySnapshot? current)
    {
        return current switch
        {
            null => "This replaces the unreadable library on this phone with the backup.",
            { Books.Count: 0, Shelves.Count: 0 } => "No saved book is replaced.",
            { Books.Count: 0 } => $"No saved book is replaced. The backup replaces the {LibraryText.ShelfCountNoun(current.Shelves.Count)} on this phone.",
            _ => $"This replaces the {LibraryText.CountNoun(current.Books.Count)} and {LibraryText.ShelfCountNoun(current.Shelves.Count)} on this phone with the backup.",
        };
    }
}
