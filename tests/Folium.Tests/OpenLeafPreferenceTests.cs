using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class OpenLeafPreferenceTests
{
    [Fact]
    public void AFileNameWithoutAWaitingRestoreChangesNothing()
    {
        string directory = NewDirectory();
        LibraryViewModel library = LibraryViewModel.Open(new FileBookStore(Path.Combine(directory, "library.json")));

        library.SetRestoreFileName("Folium backup.json");

        Assert.False(library.ShowRestore);
        Assert.Equal("Backup file", library.RestoreFileName);
        Directory.Delete(directory, recursive: true);
    }

    private static string NewDirectory()
    {
        string directory = Path.Combine(Path.GetTempPath(), "folium-tests", Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        return directory;
    }
}
