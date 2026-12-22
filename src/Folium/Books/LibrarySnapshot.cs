using System.Collections.Frozen;

namespace Folium.Books;

/// <summary>A complete set of books, shelves, and yearly goals for one atomic store operation.</summary>
public sealed record LibrarySnapshot
{
    /// <summary>Copies the books, shelves, and goals into one snapshot.</summary>
    /// <param name="books">The books in the snapshot.</param>
    /// <param name="shelves">The shelves in the snapshot.</param>
    /// <param name="goals">The number of books to finish, by calendar year. Null means no goals.</param>
    public LibrarySnapshot(IReadOnlyList<Book> books, IReadOnlyList<Shelf> shelves, IReadOnlyDictionary<int, int>? goals = null)
    {
        ArgumentNullException.ThrowIfNull(books);
        ArgumentNullException.ThrowIfNull(shelves);
        Books = Array.AsReadOnly(books.ToArray());
        Shelves = Array.AsReadOnly(shelves.ToArray());
        Goals = (goals ?? FrozenDictionary<int, int>.Empty).ToFrozenDictionary();
    }

    /// <summary>The books in the snapshot.</summary>
    public IReadOnlyList<Book> Books { get; }

    /// <summary>The shelves in the snapshot.</summary>
    public IReadOnlyList<Shelf> Shelves { get; }

    /// <summary>The number of books to finish, by calendar year.</summary>
    public IReadOnlyDictionary<int, int> Goals { get; }
}
