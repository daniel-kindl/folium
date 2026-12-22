using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One Open Library book in the words of the result list.</summary>
/// <param name="work">The provider's record.</param>
public sealed class SearchResult(SearchWork work)
{
    /// <summary>The provider's record.</summary>
    public SearchWork Work { get; } = work ?? throw new ArgumentNullException(nameof(work));

    /// <summary>The title of the suggested edition, or of the work without one.</summary>
    public string Title => string.IsNullOrWhiteSpace(Work.Suggested?.Title) ? Work.Title : Work.Suggested.Title;

    /// <summary>The first publication year and the language of the suggested edition, as far as they are known.</summary>
    public string Details => string.Join(", ", new[] { Work.FirstPublished }.Concat(LanguageName.All(Work.Suggested?.Language ?? ""))
        .Where(part => part.Length > 0));

    /// <summary>The spoken name of the row.</summary>
    public string AccessibleName => string.Join(", ", new[] { Title, Work.Authors, Details }.Where(part => part.Length > 0));
}
