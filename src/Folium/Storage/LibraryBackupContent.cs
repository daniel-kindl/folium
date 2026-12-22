using Folium.Books;

namespace Folium.Storage;

/// <summary>The library in a backup, and when it was exported.</summary>
/// <param name="Library">The books, shelves and goals.</param>
/// <param name="ExportedAt">The time of the export. Null for a backup without it, such as version 1 or 2.</param>
public sealed record LibraryBackupContent(LibrarySnapshot Library, DateTimeOffset? ExportedAt);
