using Folium.Storage;

namespace Folium.Tests;

public sealed class DirectoryFlushTests
{
    [Fact]
    public void FlushesADirectoryThatExists()
    {
        DirectoryInfo directory = Directory.CreateTempSubdirectory("folium-flush-");
        try
        {
            Assert.Equal(OperatingSystem.IsLinux(), DirectoryFlush.TryFlush(directory.FullName));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void ReportsAMissingDirectory()
    {
        Assert.False(DirectoryFlush.TryFlush(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())));
    }
}
