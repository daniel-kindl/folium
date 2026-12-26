using Folium.Books;

namespace Folium.Tests;

public sealed class IsbnTests
{
    [Theory]
    [InlineData("9780261102217", "9780261102217")]
    [InlineData("978-0-261-10221-7", "9780261102217")]
    [InlineData(" 978 0 261 10221 7 ", "9780261102217")]
    [InlineData("0261102214", "9780261102217")]
    [InlineData("0-261-10221-4", "9780261102217")]
    [InlineData("080442957X", "9780804429573")]
    [InlineData("0-8044-2957-x", "9780804429573")]
    [InlineData("9791034304783", "9791034304783")]
    [InlineData("9780306406157", "9780306406157")]
    [InlineData("9780000000002", "9780000000002")]
    [InlineData("9783161484100", "9783161484100")]
    public void AnIsbnIsReadAsIsbn13(string text, string isbn)
    {
        Assert.Equal(isbn, Isbn.Read(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Dune")]
    [InlineData("9780261102218")]
    [InlineData("0261102215")]
    [InlineData("0261102X14")]
    [InlineData("X261102214")]
    [InlineData("978026110221X")]
    [InlineData("978026110221")]
    [InlineData("97802611022170")]
    [InlineData("4006381333931")]
    [InlineData("9790260000438")]
    [InlineData("979-0-2600-0043-8")]
    [InlineData("9770317847001")]
    [InlineData("٩٧٨٠٢٦١١٠٢٢١٧")]
    public void OtherTextIsNotAnIsbn(string text)
    {
        Assert.Null(Isbn.Read(text));
    }

    [Theory]
    [InlineData("9780261102217, 0261102214", "9780261102217", "9780261102217")]
    [InlineData("0261102214;978-0-8044-2957-3", "9780261102217", "9780804429573")]
    [InlineData("unknown, 0261102214\n080442957X", "9780261102217", "9780804429573")]
    public void ATextCanHoldSeveral(string text, string first, string second)
    {
        Assert.Equal([first, second], Isbn.ReadAll(text), StringComparer.Ordinal);
    }

    [Fact]
    public void ATextWithoutAnIsbnHoldsNone()
    {
        Assert.Empty(Isbn.ReadAll("no number, 123"));
    }
}
