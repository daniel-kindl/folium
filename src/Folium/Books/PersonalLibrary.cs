using System.Collections.Frozen;

namespace Folium.Books;

/// <summary>The saved books and shelves for one person.</summary>
public sealed class PersonalLibrary
{
    private readonly IBookStore _store;
    private readonly List<Book> _books;
    private readonly List<Shelf> _shelves;
    private readonly TimeProvider _clock;

    /// <summary>Loads books and shelves from the store. The store must not be null.</summary>
    /// <param name="store">The store that holds the personal library.</param>
    /// <param name="clock">The clock that gives the local date. Null uses the system clock.</param>
    public PersonalLibrary(IBookStore store, TimeProvider? clock = null)
        : this(store, (store ?? throw new ArgumentNullException(nameof(store))).Read(), clock)
    {
    }

    private PersonalLibrary(IBookStore store, LibrarySnapshot snapshot, TimeProvider? clock)
    {
        _store = store;
        _clock = clock ?? TimeProvider.System;
        Goals = snapshot.Goals;
        _books = [.. snapshot.Books];
        _shelves = SortShelves(snapshot.Shelves);
    }

    internal static PersonalLibrary Restore(IBookStore store, LibrarySnapshot snapshot, TimeProvider? clock = null)
    {
        PersonalLibrary restored = new(store, snapshot, clock);
        store.Replace(restored.Snapshot());
        return restored;
    }

    /// <summary>A copy of the saved books.</summary>
    public IReadOnlyList<Book> Books => [.. _books];

    /// <summary>A copy of the shelves, ordered by folded name.</summary>
    public IReadOnlyList<Shelf> Shelves => [.. _shelves];

    /// <summary>The number of books to finish, by calendar year.</summary>
    public IReadOnlyDictionary<int, int> Goals { get; private set; }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    /// <summary>Saves a new book when the title and the author contain text. Duplicate text is allowed.</summary>
    /// <param name="title">The title text. Blank text is rejected.</param>
    /// <param name="author">The author text. Blank text is rejected.</param>
    /// <param name="metadata">Optional edition metadata and cover.</param>
    /// <param name="shelfIds">The shelves to assign. Null assigns no shelves.</param>
    public Book Add(string? title, string? author, BookMetadata? metadata = null, IEnumerable<Guid>? shelfIds = null)
    {
        return Add(new NewBook(title ?? string.Empty, author ?? string.Empty) { Metadata = metadata, ShelfIds = shelfIds ?? [] });
    }

    /// <summary>Saves a new book with its reading status in one write. Duplicate text is allowed.</summary>
    /// <param name="entry">The values of the new book.</param>
    /// <exception cref="ArgumentNullException">The entry is null.</exception>
    /// <exception cref="ArgumentException">The entry names an unknown shelf.</exception>
    /// <exception cref="BookInputException">The title or author is blank.</exception>
    /// <exception cref="ReadingInputException">The page count or the finish date is not possible.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the book.</exception>
    public Book Add(NewBook entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        (string title, string author) = BookText.Require(entry.Title, entry.Author);
        Book blank = new(Guid.NewGuid(), title, author, metadata: entry.Metadata, shelfIds: RequireShelfIds(entry.ShelfIds));
        Book book = ReadingRules.WithStatus(ReadingRules.WithPageCount(blank, entry.PageCount), entry.Status, entry.FinishedOn, Today);
        Save([.. _books, book], _shelves);
        _books.Add(book);
        return book;
    }

    /// <summary>Changes the title and author and keeps the identifier and shelves.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="title">The new title.</param>
    /// <param name="author">The new author.</param>
    /// <param name="metadata">Replacement metadata. Null keeps the saved metadata.</param>
    /// <param name="shelfIds">Replacement shelves. Null keeps the saved shelves.</param>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="BookInputException">The title or author is blank.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book Edit(Guid id, string? title, string? author, BookMetadata? metadata = null, IEnumerable<Guid>? shelfIds = null)
    {
        int index = IndexOf(id);
        (string validTitle, string validAuthor) = BookText.Require(title ?? string.Empty, author ?? string.Empty);
        Book updated = _books[index] with
        {
            Title = validTitle,
            Author = validAuthor,
            Metadata = metadata ?? _books[index].Metadata,
            ShelfIds = shelfIds is null ? _books[index].ShelfIds : RequireShelfIds(shelfIds),
        };
        Book[] next = [.. _books];
        next[index] = updated;
        Save(next, _shelves);
        _books[index] = updated;
        return updated;
    }

    /// <summary>Changes the reading status and the progress and dates that depend on it.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="status">The new reading status.</param>
    /// <param name="finishedOn">The finish date. Only a finished book can have one. Null means that it is not known.</param>
    /// <exception cref="ArgumentOutOfRangeException">The status is not defined.</exception>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="ReadingInputException">The finish date is not possible for the book.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book SetStatus(Guid id, ReadingStatus status, ReadingDate? finishedOn = null)
    {
        return Enum.IsDefined(status)
            ? Update(id, book => ReadingRules.WithStatus(book, status, finishedOn, Today))
            : throw new ArgumentOutOfRangeException(nameof(status), "The reading status is not a defined value.");
    }

    /// <summary>Changes the current page, or the percentage of a book without a page count.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="progress">The page or the percentage.</param>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="ReadingInputException">The value is outside the book, or the book is not being read.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book SetProgress(Guid id, int progress)
    {
        return Update(id, book => ReadingRules.WithProgress(book, progress));
    }

    /// <summary>Changes the page count and keeps the progress inside it.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="pageCount">The number of pages. Null means that it is not known.</param>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="ReadingInputException">The page count is outside the range.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book SetPageCount(Guid id, int? pageCount)
    {
        return Update(id, book => ReadingRules.WithPageCount(book, pageCount));
    }

    /// <summary>Replaces the start date and the finish date.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="startedOn">The start date. Null means that it is not known.</param>
    /// <param name="finishedOn">The finish date. Null means that it is not known.</param>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="ReadingInputException">The dates are not possible for the book.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book SetDates(Guid id, ReadingDate? startedOn, ReadingDate? finishedOn)
    {
        return Update(id, book => ReadingRules.WithDates(book, startedOn, finishedOn, Today));
    }

    /// <summary>Puts back the status, progress, and dates that a book had before a change.</summary>
    /// <param name="previous">The book before the change.</param>
    /// <exception cref="ArgumentNullException">The book is null.</exception>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book RestoreReading(Book previous)
    {
        ArgumentNullException.ThrowIfNull(previous);
        return Update(previous.Id, book => book with
        {
            Status = previous.Status,
            Progress = previous.Progress,
            StartedOn = previous.StartedOn,
            FinishedOn = previous.FinishedOn,
        });
    }

    /// <summary>Changes or removes the goal of a year.</summary>
    /// <param name="year">The calendar year.</param>
    /// <param name="books">The number of books to finish, from 1 to 999. Null removes the goal.</param>
    /// <exception cref="ArgumentOutOfRangeException">The year or the number is outside the range.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public void SetGoal(int year, int? books)
    {
        Dictionary<int, int> goals = [with(Goals)];
        _ = goals.Remove(year);
        if (books is int goal)
        {
            goals[year] = ReadingRules.IsGoal(year, goal) ? goal : throw new ArgumentOutOfRangeException(nameof(books), "A goal must be from 1 to 999 books.");
        }

        LibrarySnapshot next = new(_books, _shelves, goals);
        _store.Replace(next);
        Goals = next.Goals;
    }

    /// <summary>Replaces every saved book and removes shelves, their memberships, and goals.</summary>
    /// <param name="books">The books that replace the saved list.</param>
    /// <exception cref="ArgumentNullException">The book list is null.</exception>
    /// <exception cref="ArgumentException">A book in the list is null.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the new snapshot.</exception>
    public void ReplaceAll(IReadOnlyList<Book> books)
    {
        ArgumentNullException.ThrowIfNull(books);
        FrozenSet<Guid> noShelves = Array.Empty<Guid>().ToFrozenSet();
        Book[] replacements = [.. books.Select(book => book is null
            ? throw new ArgumentException("The library cannot replace an empty book.", nameof(books))
            : book with { ShelfIds = noShelves })];
        LibrarySnapshot next = new(replacements, []);
        _store.Replace(next);
        Goals = next.Goals;
        _books.Clear();
        _books.AddRange(next.Books);
        _shelves.Clear();
    }

    /// <summary>Replaces all saved books, shelves, and goals in one write.</summary>
    /// <param name="snapshot">The complete personal library.</param>
    /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the new snapshot.</exception>
    public void ReplaceSnapshot(LibrarySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        LibrarySnapshot next = new(snapshot.Books, snapshot.Shelves, snapshot.Goals);
        _store.Replace(next);
        Goals = next.Goals;
        _books.Clear();
        _books.AddRange(next.Books);
        _shelves.Clear();
        _shelves.AddRange(SortShelves(next.Shelves));
    }

    /// <summary>Creates an empty shelf.</summary>
    /// <param name="name">The shelf name.</param>
    /// <exception cref="ShelfNameException">The name is invalid or already in use.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the new shelf.</exception>
    public Shelf CreateShelf(string? name)
    {
        ShelfName validName = RequireUniqueName(name, except: null);
        Shelf shelf = new(Guid.NewGuid(), validName.Value);
        List<Shelf> next = SortShelves([.. _shelves, shelf]);
        Save(_books, next);
        _shelves.Clear();
        _shelves.AddRange(next);
        return shelf;
    }

    /// <summary>Changes a shelf name.</summary>
    /// <param name="id">The shelf identifier.</param>
    /// <param name="name">The new shelf name.</param>
    /// <exception cref="MissingShelfException">The library does not contain the shelf.</exception>
    /// <exception cref="ShelfNameException">The name is invalid or already in use.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Shelf RenameShelf(Guid id, string? name)
    {
        int index = ShelfIndexOf(id);
        ShelfName validName = RequireUniqueName(name, except: id);
        Shelf renamed = _shelves[index] with { Name = validName.Value };
        Shelf[] next = [.. _shelves];
        next[index] = renamed;
        List<Shelf> ordered = SortShelves(next);
        Save(_books, ordered);
        _shelves.Clear();
        _shelves.AddRange(ordered);
        return renamed;
    }

    /// <summary>Deletes a shelf and removes its identifier from every book.</summary>
    /// <param name="id">The shelf identifier.</param>
    /// <exception cref="MissingShelfException">The library does not contain the shelf.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public void DeleteShelf(Guid id)
    {
        int index = ShelfIndexOf(id);
        List<Shelf> nextShelves = [.. _shelves];
        nextShelves.RemoveAt(index);
        Book[] nextBooks = [.. _books.Select(book => book.ShelfIds.Contains(id)
            ? book with { ShelfIds = book.ShelfIds.Where(shelfId => shelfId != id).ToFrozenSet() }
            : book)];
        Save(nextBooks, nextShelves);
        _shelves.RemoveAt(index);
        _books.Clear();
        _books.AddRange(nextBooks);
    }

    /// <summary>Replaces the shelves assigned to one book.</summary>
    /// <param name="bookId">The book identifier.</param>
    /// <param name="shelfIds">The shelf identifiers to assign.</param>
    /// <exception cref="ArgumentNullException">The shelf identifier list is null.</exception>
    /// <exception cref="ArgumentException">The list contains an unknown shelf.</exception>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public Book SetShelves(Guid bookId, IEnumerable<Guid> shelfIds)
    {
        ArgumentNullException.ThrowIfNull(shelfIds);
        int bookIndex = IndexOf(bookId);
        HashSet<Guid> validIds = [.. _shelves.Select(shelf => shelf.Id)];
        FrozenSet<Guid> assigned = shelfIds.ToFrozenSet();
        if (assigned.Any(id => !validIds.Contains(id)))
        {
            throw new ArgumentException("The shelf list contains an unknown shelf.", nameof(shelfIds));
        }

        Book updated = _books[bookIndex] with { ShelfIds = assigned };
        Book[] next = [.. _books];
        next[bookIndex] = updated;
        Save(next, _shelves);
        _books[bookIndex] = updated;
        return updated;
    }

    /// <summary>Deletes the book. A second removal of the same identifier fails.</summary>
    /// <param name="id">The book identifier.</param>
    /// <exception cref="MissingBookException">The library does not contain the book.</exception>
    /// <exception cref="Storage.LibraryStoreException">The store cannot write the change.</exception>
    public void Remove(Guid id)
    {
        int index = IndexOf(id);
        List<Book> next = [.. _books];
        next.RemoveAt(index);
        Save(next, _shelves);
        _books.RemoveAt(index);
    }

    private Book Update(Guid id, Func<Book, Book> change)
    {
        int index = IndexOf(id);
        Book updated = change(_books[index]);
        Book[] next = [.. _books];
        next[index] = updated;
        Save(next, _shelves);
        _books[index] = updated;
        return updated;
    }

    private void Save(IReadOnlyList<Book> books, IReadOnlyList<Shelf> shelves)
    {
        _store.Replace(new(books, shelves, Goals));
    }

    private int IndexOf(Guid id)
    {
        int index = _books.FindIndex(book => book.Id == id);
        return index < 0 ? throw new MissingBookException(id) : index;
    }

    private int ShelfIndexOf(Guid id)
    {
        int index = _shelves.FindIndex(shelf => shelf.Id == id);
        return index < 0 ? throw new MissingShelfException(id) : index;
    }

    private ShelfName RequireUniqueName(string? name, Guid? except)
    {
        ShelfName valid = ShelfName.Parse(name);
        return _shelves.Exists(shelf => shelf.Id != except
            && string.Equals(ShelfName.Parse(shelf.Name).FoldedValue, valid.FoldedValue, StringComparison.OrdinalIgnoreCase))
            ? throw new ShelfNameException("A shelf with this name already exists.")
            : valid;
    }

    private FrozenSet<Guid> RequireShelfIds(IEnumerable<Guid> shelfIds)
    {
        FrozenSet<Guid> assigned = shelfIds.ToFrozenSet();
        HashSet<Guid> validIds = [.. _shelves.Select(shelf => shelf.Id)];
        return assigned.Any(id => !validIds.Contains(id))
            ? throw new ArgumentException("The shelf list contains an unknown shelf.", nameof(shelfIds))
            : assigned;
    }

    private static List<Shelf> SortShelves(IEnumerable<Shelf> shelves)
    {
        return [.. shelves.OrderBy(shelf => BookText.FoldForSearch(shelf.Name), StringComparer.OrdinalIgnoreCase)
            .ThenBy(shelf => shelf.Name, StringComparer.Ordinal)
            .ThenBy(shelf => shelf.Id)];
    }

    private LibrarySnapshot Snapshot()
    {
        return new(_books, _shelves, Goals);
    }
}
