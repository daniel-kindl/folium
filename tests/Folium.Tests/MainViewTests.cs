using System.Xml.Linq;
using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class MainViewTests : IDisposable
{
    private readonly List<string> _directories = [];

    public void Dispose()
    {
        foreach (string directory in _directories)
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void FailedStatusChangeShowsTheErrorOnTheBookScreen()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new FailOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("finished");
        viewModel.Reading!.ConfirmDate();

        Assert.True(viewModel.ShowDetails);
        Assert.Equal("Folium could not save this status.", viewModel.SaveError);
        AssertViewShowsSaveError("BookScreen");
    }

    [Fact]
    public void MissingBookShowsTheErrorOnTheLibraryScreen()
    {
        string path = NewPath();
        LibraryViewModel viewModel = LibraryViewModel.Open(new MissingOnSecondWriteStore(new FileBookStore(path)));
        Add(viewModel, "Dune", "Frank Herbert");
        viewModel.OpenCommand.Execute(viewModel.Books[0].Id);

        viewModel.SetStatusCommand.Execute("reading");

        Assert.True(viewModel.ShowLibrary);
        Assert.Equal("Folium could not find that book.", viewModel.SaveError);
        AssertViewShowsSaveError("LibraryScreen");
    }

    [Fact]
    public void LoadErrorScreenAnnouncesSaveError()
    {
        AssertViewShowsSaveError("LoadErrorScreen");
    }

    [Fact]
    public void ShelfDeleteDialogAnnouncesAWriteFailure()
    {
        XElement view = XElement.Load(ViewPath());
        XElement message = view.Descendants()
            .Single(element => string.Equals(Binding(element, "Text"), "ShelfState.DeleteMessage", StringComparison.Ordinal));
        XElement dialog = message.Parent!.Parent!;
        XElement error = dialog.Descendants().Single(element =>
            string.Equals(Binding(element, "Text"), "ShelfState.ShelfNameError", StringComparison.Ordinal));

        Assert.Equal("Assertive", error.Attribute("AutomationProperties.LiveSetting")?.Value);
    }

    [Fact]
    public void ShelfControlsExposeTheCurrentShelfNameAndTheirActions()
    {
        XElement filterButton = XElement.Load(ViewPath("LibraryScreen")).Descendants().Single(element =>
            string.Equals(Binding(element, "Command"), "ToggleFilterSheetCommand", StringComparison.Ordinal));
        string?[] actions = [.. XElement.Load(ViewPath("ShelvesScreen")).Descendants()
            .Select(element => element.Attribute("AutomationProperties.Name")?.Value).Where(name => name?.StartsWith("{Binding Name", StringComparison.Ordinal) == true)];

        Assert.Equal("FilterControlLabel", Binding(filterButton, "AutomationProperties.Name"));
        Assert.Equal("{Binding FilterControlLabel, StringFormat='{}{0}, filter and sort'}", filterButton.Attribute("AutomationProperties.HelpText")?.Value);
        Assert.Equal(["{Binding Name, StringFormat='Rename {0}'}", "{Binding Name, StringFormat='Delete {0}'}"], actions, StringComparer.Ordinal);
    }

    [Fact]
    public void LibraryCountTextWrapsWhenFiltersNeedMoreSpace()
    {
        XElement view = XElement.Load(ViewPath("LibraryScreen"));
        XElement count = view.Descendants().Single(element =>
            string.Equals(Binding(element, "Text"), "CountLabel", StringComparison.Ordinal));

        Assert.Equal("Wrap", count.Attribute("TextWrapping")?.Value);
    }

    private static void AssertViewShowsSaveError(string name)
    {
        XElement error = XElement.Load(ViewPath(name)).Descendants().Single(IsSaveError);

        Assert.Equal("Assertive", error.Attribute("AutomationProperties.LiveSetting")?.Value);
    }

    private static bool IsSaveError(XElement element)
    {
        return string.Equals(element.Name.LocalName, "TextBlock", StringComparison.Ordinal)
            && string.Equals(Binding(element, "Text"), "SaveError", StringComparison.Ordinal)
            && string.Equals(Binding(element, "AutomationProperties.Name"), "SaveError", StringComparison.Ordinal)
            && string.Equals(Binding(element, "IsVisible"), "SaveError", StringComparison.Ordinal);
    }

    private static string? Binding(XElement element, string attributeName)
    {
        string? value = element.Attribute(attributeName)?.Value;
        if (value?.StartsWith("{Binding ", StringComparison.Ordinal) != true || !value.EndsWith('}', StringComparison.Ordinal))
        {
            return null;
        }

        string body = value["{Binding ".Length..^1];
        int comma = body.IndexOf(',', StringComparison.Ordinal);
        return (comma < 0 ? body : body[..comma]).Trim();
    }

    private static string ViewPath(string name = "MainView")
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string candidate = Path.Combine(directory.FullName, "src", "Folium", "Views", name + ".axaml");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"{name}.axaml was not found from the test output directory.");
    }

    private string NewPath()
    {
        string directory = Path.Combine(Path.GetTempPath(), "folium-" + Guid.NewGuid().ToString("N"));
        _ = Directory.CreateDirectory(directory);
        _directories.Add(directory);
        return Path.Combine(directory, "library.json");
    }

    private static void Add(LibraryViewModel viewModel, string title, string author)
    {
        viewModel.AddByHand(title, author);
    }

    private sealed class MissingOnSecondWriteStore(IBookStore store) : IBookStore
    {
        private int _writes;

        public LibrarySnapshot Read()
        {
            return store.Read();
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _writes++;
            if (_writes > 1)
            {
                throw new MissingBookException(snapshot.Books[0].Id);
            }

            store.Replace(snapshot);
        }
    }

    private sealed class FailOnSecondWriteStore(IBookStore store) : IBookStore
    {
        private int _writes;

        public LibrarySnapshot Read()
        {
            return store.Read();
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _writes++;
            if (_writes > 1)
            {
                throw new LibraryStoreException("Folium could not write the library file.");
            }

            store.Replace(snapshot);
        }
    }
}
