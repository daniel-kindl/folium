using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One Open Library cover. A missing or failed cover stays empty and gives no message.</summary>
public sealed class OnlineCover : ObservableModel
{
    private readonly OnlineLoad _load = new();
    private readonly IBookSearch _provider;
    private readonly int? _id;
    private readonly Func<bool> _canLoad;
    private Task _running = Task.CompletedTask;
    private bool _isLoaded;

    /// <summary>Creates a cover that is not loaded.</summary>
    /// <param name="provider">The metadata provider.</param>
    /// <param name="id">The provider's cover identifier. Null means that the edition has no cover.</param>
    /// <param name="canLoad">False while the list of the cover is not open.</param>
    internal OnlineCover(IBookSearch provider, int? id, Func<bool> canLoad)
    {
        _provider = provider;
        _id = id;
        _canLoad = canLoad;
    }

    /// <summary>True when the provider has a cover.</summary>
    public bool Exists => _id is > 0;

    /// <summary>The image. Empty until it is loaded.</summary>
    public ReadOnlyMemory<byte> Bytes { get; private set; }

    /// <summary>True when the person can see the place of the cover. Only such a cover loads, and a cover that leaves the screen stops waiting.</summary>
    public bool IsOnScreen
    {
        get;
        set
        {
            field = value;
            if (value)
            {
                Resume();
            }
            else
            {
                Cancel();
            }
        }
    }

    /// <summary>Loads the cover, or waits for the running request. A failure leaves the cover empty.</summary>
    internal Task LoadAsync()
    {
        if (_isLoaded || !Exists)
        {
            return Task.CompletedTask;
        }

        if (!_load.IsBusy)
        {
            _running = _load.RunAsync(async token =>
            {
                byte[]? bytes = await _provider.CoverAsync(_id!.Value, token).ConfigureAwait(true);
                return () => Show(bytes);
            });
        }

        return _running;
    }

    /// <summary>Loads the cover when the person can see it.</summary>
    internal void Resume()
    {
        if (IsOnScreen && _canLoad())
        {
            _ = LoadAsync();
        }
    }

    /// <summary>Stops the request.</summary>
    internal void Cancel()
    {
        _load.Cancel();
    }

    private void Show(byte[]? bytes)
    {
        _isLoaded = true;
        Bytes = bytes;
        Raise(nameof(Bytes));
    }
}
