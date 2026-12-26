namespace Folium.Books;

/// <summary>Reads the number of a book in both of its forms.</summary>
internal static class Isbn
{
    private const int OLD_LENGTH = 10;
    private const int LENGTH = 13;
    private const char OLD_TEN = 'X';

    /// <summary>The start of an ISMN, the number of sheet music.</summary>
    private const string MUSIC = "9790";

    private static readonly char[] Separators = [',', ';', '\n'];

    /// <summary>The ISBN-13 of an ISBN-13 or ISBN-10, with or without hyphens and spaces. Null for other text.</summary>
    /// <param name="text">The text to read.</param>
    public static string? Read(string text)
    {
        string number = string.Concat(text.Where(sign => sign != '-' && !char.IsWhiteSpace(sign))).ToUpperInvariant();
        return number.Length switch
        {
            LENGTH when IsNew(number) => number,
            OLD_LENGTH when IsOld(number) => Convert(number),
            _ => null,
        };
    }

    /// <summary>The ISBN-13 of each number in a text with commas, semicolons or lines between them.</summary>
    /// <param name="text">The text to read.</param>
    public static IEnumerable<string> ReadAll(string text)
    {
        return text.Split(Separators).Select(Read).OfType<string>();
    }

    private static bool IsNew(string number)
    {
        return number.All(char.IsAsciiDigit)
            && (number.StartsWith("978", StringComparison.Ordinal) || number.StartsWith("979", StringComparison.Ordinal))
            && !number.StartsWith(MUSIC, StringComparison.Ordinal)
            && CheckDigit(number) == number[^1];
    }

    private static bool IsOld(string number)
    {
        if (!number.Take(OLD_LENGTH - 1).All(char.IsAsciiDigit) || (number[^1] != OLD_TEN && !char.IsAsciiDigit(number[^1])))
        {
            return false;
        }

        int sum = number.Select((sign, index) => (OLD_LENGTH - index) * (sign == OLD_TEN ? 10 : sign - '0')).Sum();
        return sum % 11 == 0;
    }

    private static string Convert(string old)
    {
        string number = "978" + old[..^1];
        return number + CheckDigit(number);
    }

    private static char CheckDigit(string number)
    {
        int sum = number.Take(LENGTH - 1).Select((sign, index) => (sign - '0') * (index % 2 == 0 ? 1 : 3)).Sum();
        return (char)('0' + ((10 - (sum % 10)) % 10));
    }
}
