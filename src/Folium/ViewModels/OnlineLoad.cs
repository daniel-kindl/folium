using System.Diagnostics;
using Folium.Search;

namespace Folium.ViewModels;

/// <summary>One Open Library request at a time, with its progress and its failure. A newer request replaces the running one.</summary>
public sealed class OnlineLoad : ObservableModel
{
    private CancellationTokenSource? _running;
    private Func<CancellationToken, Task<Action>>? _last;

    /// <summary>True while a request runs.</summary>
    public bool IsBusy => _running is not null;

    /// <summary>The message of the failed request. Empty when there is none.</summary>
    public string Failure { get; private set; } = "";

    /// <summary>True when the last request failed.</summary>
    public bool HasFailed => Failure.Length > 0;

    /// <summary>True when the last request failed because there is no connection.</summary>
    public bool IsOffline { get; private set; }

    /// <summary>Runs a request and shows its result, unless the request was replaced or canceled.</summary>
    /// <param name="load">Loads the data and returns the action that shows it.</param>
    internal async Task RunAsync(Func<CancellationToken, Task<Action>> load)
    {
        Cancel();
        _last = load;
        using CancellationTokenSource running = new();
        _running = running;
        Changed();
        Action? show = null;
        try
        {
            show = await load(running.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (running.IsCancellationRequested)
        {
            // The next request or Cancel already set the state.
        }
        catch (SearchException exception)
        {
            Trace.TraceError(exception.ToString());
            show = () => Fail(exception);
        }
        catch (Exception exception) when (exception is not SearchException)
        {
            // Nobody awaits this request. Without a failure the screen would look as if Open Library had answered.
            Trace.TraceError(exception.ToString());
            show = () => Fail(new SearchException("Folium could not read the answer from Open Library. Try again.", exception));
        }
        finally
        {
            if (ReferenceEquals(_running, running))
            {
                _running = null;
                show?.Invoke();
                Changed();
            }
        }
    }

    /// <summary>Runs the last request again.</summary>
    internal Task RetryAsync()
    {
        return _last is null ? Task.CompletedTask : RunAsync(_last);
    }

    /// <summary>Stops the running request and removes the failure.</summary>
    internal void Cancel()
    {
        CancellationTokenSource? running = _running;
        _running = null;
        Failure = "";
        IsOffline = false;
        running?.Cancel();
        Changed();
    }

    private void Fail(SearchException exception)
    {
        Failure = exception.IsOffline ? "You are offline. Your library still works." : exception.Message;
        IsOffline = exception.IsOffline;
    }

    private void Changed()
    {
        Raise(nameof(IsBusy), nameof(Failure), nameof(HasFailed), nameof(IsOffline));
    }
}
