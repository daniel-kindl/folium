using System.Globalization;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One edition in the words of the edition list.</summary>
/// <param name="edition">The provider's record.</param>
/// <param name="isCurrent">True when the book uses this edition.</param>
/// <param name="cover">The cover of the edition.</param>
public sealed class EditionChoice(SearchEdition edition, bool isCurrent, OnlineCover cover)
{
    /// <summary>The provider's record.</summary>
    public SearchEdition Edition { get; } = edition ?? throw new ArgumentNullException(nameof(edition));

    /// <summary>True when the book uses this edition.</summary>
    public bool IsCurrent { get; } = isCurrent;

    /// <summary>The cover of the edition.</summary>
    public OnlineCover Cover { get; } = cover;

    /// <summary>The names of the languages.</summary>
    public IReadOnlyList<string> Languages { get; } = LanguageName.All(edition.Language);

    /// <summary>The language and the publication date, or the title when neither is known.</summary>
    public string Heading => Label(Edition);

    /// <summary>The page count in words.</summary>
    public string PagesLabel => Edition.Pages is int pages
        ? string.Create(CultureInfo.InvariantCulture, $"{pages} {(pages == 1 ? "page" : "pages")}")
        : "Page count unknown";

    /// <summary>The spoken name of the row.</summary>
    public string AccessibleName => string.Join(", ", new[] { Edition.Title, Heading, Edition.Publisher, PagesLabel, IsCurrent ? "Selected" : "" }
        .Where(part => part.Length > 0));

    /// <summary>The language and the publication date of an edition, or its title when neither is known.</summary>
    /// <param name="edition">The provider's record.</param>
    internal static string Label(SearchEdition edition)
    {
        string label = string.Join(", ", LanguageName.All(edition.Language).Append(edition.PublicationDate).Where(part => part.Length > 0));
        return label.Length > 0 ? label : edition.Title;
    }
}
