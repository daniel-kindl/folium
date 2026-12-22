using System.Text.Json;

namespace Folium.Storage;

/// <summary>Loads and saves whether covers are kept on the device. The answer is not a part of the library or its backup.</summary>
/// <param name="path">The settings file path.</param>
public sealed class CoverSettingsFile(string path)
{
    private readonly string _path = path ?? throw new ArgumentNullException(nameof(path));

    /// <summary>Reads the answer. Null means that the person was not asked. A missing or damaged file has no answer.</summary>
    public bool? Read()
    {
        try
        {
            using FileStream stream = File.OpenRead(_path);
            return JsonSerializer.Deserialize<Document>(stream)?.KeepCovers;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>Atomically writes the answer.</summary>
    /// <param name="keepCovers">True when covers are kept.</param>
    public void Write(bool keepCovers)
    {
        AtomicFile.Write(_path, JsonSerializer.SerializeToUtf8Bytes(new Document(keepCovers)));
    }

    private sealed record Document(bool? KeepCovers);
}
