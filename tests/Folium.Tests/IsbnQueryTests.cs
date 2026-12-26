using Folium.Books;

namespace Folium.Tests;

public sealed class IsbnQueryTests
{
    [Theory]
    [InlineData("9780261102217")]
    [InlineData("978-0-261-10221-7")]
    [InlineData("978 0 261 10221 7")]
    [InlineData("0261102214")]
    public void AnIsbnFindsTheSavedBookInEitherForm(string query)
    {
        Book both = Saved("9780261102217, 0261102214");
        Book older = Saved("0-261-10221-4");
        Book other = Saved("9780804429573");
        Book none = new(Guid.NewGuid(), "The Hobbit", "J.R.R. Tolkien");

        IReadOnlyList<Book> found = LibraryQuery.Apply([both, older, other, none], status: null, shelfId: null, query, sort: "title-asc");

        Assert.Equal(new[] { both.Id, older.Id }.Order(), found.Select(book => book.Id));
    }

    [Theory]
    [InlineData("026110")]
    [InlineData("9780261102218")]
    public void APartOrAWrongNumberFindsNoIsbn(string query)
    {
        Assert.Empty(LibraryQuery.Apply([Saved("9780261102217, 0261102214")], status: null, shelfId: null, query, sort: "title-asc"));
    }

    [Fact]
    public void ANumberInATitleStillMatches()
    {
        Book book = new(Guid.NewGuid(), "About 9780261102217", "Writer");

        Assert.Equal([book], LibraryQuery.Apply([book], status: null, shelfId: null, "9780261102217", sort: "title-asc"));
    }

    private static Book Saved(string isbn)
    {
        BookMetadata metadata = new("/works/OL1W", "/books/OL1M", "", "", isbn, "", "", "", CoverId: null, ReadOnlyMemory<byte>.Empty);
        return new Book(Guid.NewGuid(), "The Hobbit", "J.R.R. Tolkien", metadata: metadata);
    }
}
