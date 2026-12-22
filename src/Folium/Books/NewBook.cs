namespace Folium.Books;

/// <summary>The values that a person gives for a book that is not saved yet.</summary>
/// <param name="Title">The title text. Blank text is rejected when the book is saved.</param>
/// <param name="Author">The author text. Blank text is rejected when the book is saved.</param>
public sealed record NewBook(string Title, string Author)
{
    /// <summary>The reading status.</summary>
    public ReadingStatus Status { get; init; }

    /// <summary>The number of pages. Null when it is not known.</summary>
    public int? PageCount { get; init; }

    /// <summary>The finish date of a finished book. Null when it is not known.</summary>
    public ReadingDate? FinishedOn { get; init; }

    /// <summary>Optional edition metadata and cover.</summary>
    public BookMetadata? Metadata { get; init; }

    /// <summary>The shelves that hold the book.</summary>
    public IEnumerable<Guid> ShelfIds { get; init; } = [];
}
