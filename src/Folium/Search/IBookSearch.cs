namespace Folium.Search;

/// <summary>Reads provider metadata without access to the personal library.</summary>
public interface IBookSearch
{
    /// <summary>Searches works by title, author or ISBN. Each request asks for one raw page.</summary>
    /// <param name="text">The text to search.</param>
    /// <param name="page">A page number, starting at one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<SearchPage<SearchWork>> SearchAsync(string text, int page, CancellationToken cancellationToken);

    /// <summary>Reads one raw page of editions for a work.</summary>
    /// <param name="workKey">The provider work path.</param>
    /// <param name="page">A page number, starting at one.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<SearchPage<SearchEdition>> EditionsAsync(string workKey, int page, CancellationToken cancellationToken);

    /// <summary>Reads one edition. Each author name that is not known takes one more request.</summary>
    /// <param name="editionKey">The provider edition path.</param>
    /// <param name="knownAuthors">The author names of the work. Blank text reads the names of the edition.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<SearchEdition> PreviewAsync(string editionKey, string knownAuthors, CancellationToken cancellationToken);

    /// <summary>Reads a cover by identifier. Returns null when no image exists.</summary>
    /// <param name="coverId">The provider cover identifier.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    Task<byte[]?> CoverAsync(int coverId, CancellationToken cancellationToken);
}
