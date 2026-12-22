using System.Diagnostics;

namespace Folium.Storage;

/// <summary>Stores the choice between the library list and the library grid.</summary>
/// <param name="path">The path of the choice file.</param>
internal sealed class ViewChoiceFile(string path)
{
    internal bool ReadIsGrid()
    {
        try
        {
            return File.Exists(path) && string.Equals(File.ReadAllText(path).Trim(), "grid", StringComparison.Ordinal);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning(exception.ToString());
            return false;
        }
    }

    internal void Save(bool isGrid)
    {
        try
        {
            File.WriteAllText(path, isGrid ? "grid" : "list");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The view choice is a preference. The library stays usable when the file does not write.
            Trace.TraceWarning(exception.ToString());
        }
    }
}
