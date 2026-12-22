using System.Windows.Input;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>The cover of a book that is being added, with the question whether covers are kept.</summary>
public sealed class AddCover : ObservableModel
{
    private readonly IBookSearch _provider;
    private readonly CoverSettings _settings;
    private Action<ReadOnlyMemory<byte>>? _next;

    /// <summary>Starts without a cover.</summary>
    /// <param name="provider">The metadata provider.</param>
    /// <param name="settings">Whether covers are kept.</param>
    internal AddCover(IBookSearch provider, CoverSettings settings)
    {
        _provider = provider;
        _settings = settings;
        Image = Create(id: null);
    }

    /// <summary>Answers the question with yes and goes on with the save.</summary>
    public ICommand KeepCommand => field ??= new RelayCommand(_ => Answer(keepCovers: true), _ => true);

    /// <summary>Answers the question with no and goes on with the save.</summary>
    public ICommand DeclineCommand => field ??= new RelayCommand(_ => Answer(keepCovers: false), _ => true);

    /// <summary>Closes the question without an answer. Nothing is saved.</summary>
    public ICommand CancelCommand => field ??= new RelayCommand(_ => _ = Cancel(), _ => true);

    /// <summary>The cover of the edition.</summary>
    public OnlineCover Image { get; private set; }

    /// <summary>True when the question is open.</summary>
    public bool IsAsking { get; private set; }

    /// <summary>True while a save waits for the cover.</summary>
    public bool IsLoading => IsBusy && !IsAsking;

    /// <summary>True from the start of a save until the cover is decided.</summary>
    internal bool IsBusy => _next is not null;

    /// <summary>Takes the cover of another edition and loads it.</summary>
    /// <param name="coverId">The provider's cover identifier, or null.</param>
    internal void Use(int? coverId)
    {
        Image.Cancel();
        Image = Create(coverId);
        Raise(nameof(Image));
        _ = Image.LoadAsync();
    }

    /// <summary>Decides the cover of a book that is being saved. The first time, the person gets the question.</summary>
    /// <param name="next">Called with the image to save, or with an empty one. Not called after <see cref="Cancel"/>.</param>
    internal void Take(Action<ReadOnlyMemory<byte>> next)
    {
        _next = next;
        if (Image.Exists && !_settings.IsAnswered)
        {
            SetAsking(isAsking: true);
            return;
        }

        _ = GoOnAsync(next);
    }

    /// <summary>Ends the question or the wait. Returns false when there was none.</summary>
    internal bool Cancel()
    {
        if (!IsBusy)
        {
            return false;
        }

        _next = null;
        SetAsking(isAsking: false);
        return true;
    }

    /// <summary>Ends the save and the request.</summary>
    internal void Stop()
    {
        _ = Cancel();
        Image.Cancel();
    }

    private void Answer(bool keepCovers)
    {
        // A second tap can arrive before the question closes.
        if (!IsAsking || _next is not Action<ReadOnlyMemory<byte>> next)
        {
            return;
        }

        _settings.Answer(keepCovers);
        SetAsking(isAsking: false);
        _ = GoOnAsync(next);
    }

    private async Task GoOnAsync(Action<ReadOnlyMemory<byte>> next)
    {
        if (_settings.KeepsCovers)
        {
            Raise(nameof(IsLoading));
            await Image.LoadAsync().ConfigureAwait(true);
        }

        // Back can end this save, and a second save can start, before the cover arrives.
        if (ReferenceEquals(_next, next))
        {
            _next = null;
            Raise(nameof(IsLoading));
            next(_settings.KeepsCovers ? Image.Bytes : ReadOnlyMemory<byte>.Empty);
        }
    }

    private void SetAsking(bool isAsking)
    {
        IsAsking = isAsking;
        Raise(nameof(IsAsking), nameof(IsLoading));
    }

    private OnlineCover Create(int? id)
    {
        return new OnlineCover(_provider, id, () => true);
    }
}
