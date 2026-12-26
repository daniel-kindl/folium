using System.Collections.Frozen;
using System.Globalization;

namespace Folium.Search;

/// <summary>Gives the English name of the three-letter language codes that Open Library uses.</summary>
internal static class LanguageName
{
    /// <summary>Open Library uses the library codes. These differ from the codes that .NET knows.</summary>
    private static readonly FrozenDictionary<string, string> LibraryCodes = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["alb"] = "sqi",
        ["arm"] = "hye",
        ["baq"] = "eus",
        ["bur"] = "mya",
        ["chi"] = "zho",
        ["cze"] = "ces",
        ["dut"] = "nld",
        ["fre"] = "fra",
        ["geo"] = "kat",
        ["ger"] = "deu",
        ["gre"] = "ell",
        ["ice"] = "isl",
        ["mac"] = "mkd",
        ["mao"] = "mri",
        ["may"] = "msa",
        ["per"] = "fas",
        ["rum"] = "ron",
        ["slo"] = "slk",
        ["tib"] = "bod",
        ["wel"] = "cym",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly Lazy<FrozenDictionary<string, string>> Names = new(() => CultureInfo.GetCultures(CultureTypes.NeutralCultures)
        .Where(culture => culture.ThreeLetterISOLanguageName.Length == 3)
        .GroupBy(culture => culture.ThreeLetterISOLanguageName, StringComparer.Ordinal)
        .ToFrozenDictionary(group => group.Key, group => group.OrderBy(culture => culture.Name.Length).First().EnglishName, StringComparer.Ordinal));

    /// <summary>The name of each code. An unknown code stays as it is.</summary>
    /// <param name="codes">The codes of one edition, with commas between them.</param>
    public static IReadOnlyList<string> All(string codes)
    {
        return [.. codes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(One)];
    }

    private static string One(string code)
    {
        return Names.Value.GetValueOrDefault(LibraryCodes.GetValueOrDefault(code, code), code);
    }
}
