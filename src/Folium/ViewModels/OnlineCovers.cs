using Folium.Search;

namespace Folium.ViewModels;

/// <summary>The covers of one list. They load only while the list is open.</summary>
/// <param name="provider">The metadata provider.</param>
internal sealed class OnlineCovers(IBookSearch provider)
{
    private readonly List<OnlineCover> _covers = [];
    private bool _isOpen = true;

    /// <summary>Adds the cover of a new row.</summary>
    /// <param name="id">The provider's cover identifier, or null.</param>
    public OnlineCover Add(int? id)
    {
        OnlineCover cover = new(provider, id, () => _isOpen);
        _covers.Add(cover);
        return cover;
    }

    /// <summary>Loads the covers on the screen again after <see cref="Stop"/>.</summary>
    public void Resume()
    {
        _isOpen = true;
        _covers.ForEach(cover => cover.Resume());
    }

    /// <summary>Stops all requests until <see cref="Resume"/>.</summary>
    public void Stop()
    {
        _isOpen = false;
        CancelAll();
    }

    /// <summary>Stops all requests and forgets the rows.</summary>
    public void Clear()
    {
        CancelAll();
        _covers.Clear();
    }

    private void CancelAll()
    {
        _covers.ForEach(cover => cover.Cancel());
    }
}
