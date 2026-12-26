namespace Folium.Search;

/// <summary>Lets one request run at a time and spaces their starts. A waiting cover goes after every other waiting request.</summary>
internal sealed class RequestQueue : IDisposable
{
    /// <summary>A timer accepts about 49 days at most. A longer wait takes more than one turn of the timer.</summary>
    private static readonly TimeSpan LongestTimer = TimeSpan.FromDays(1);

    private readonly Lock _lock = new();
    private readonly LinkedList<TaskCompletionSource> _requests = new();
    private readonly LinkedList<TaskCompletionSource> _covers = new();
    private readonly TimeProvider _time;
    private readonly ITimer _timer;
    private readonly long _created;
    private TimeSpan _next;
    private bool _isBusy;

    /// <summary>Creates an empty queue.</summary>
    /// <param name="time">The clock that spaces the requests.</param>
    internal RequestQueue(TimeProvider time)
    {
        _time = time;
        _created = time.GetTimestamp();
        _timer = time.CreateTimer(_ => StartNext(), state: null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>Stops the timer. Call only after pending requests finish.</summary>
    public void Dispose()
    {
        _timer.Dispose();
    }

    /// <summary>Waits for a turn. Each turn ends with <see cref="Leave"/>.</summary>
    /// <param name="isCover">True for a cover, which gives way to other requests.</param>
    /// <param name="cancellationToken">Leaves the queue.</param>
    internal async Task EnterAsync(bool isCover, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        TaskCompletionSource turn = new(TaskCreationOptions.RunContinuationsAsynchronously);
        LinkedList<TaskCompletionSource> line = isCover ? _covers : _requests;
        lock (_lock)
        {
            _ = line.AddLast(turn);
        }

        CancellationTokenRegistration registration = cancellationToken.Register(() => Cancel(line, turn, cancellationToken));
        await using (registration.ConfigureAwait(false))
        {
            StartNext();
            await turn.Task.ConfigureAwait(false);
        }
    }

    /// <summary>Ends a turn.</summary>
    internal void Leave()
    {
        lock (_lock)
        {
            _isBusy = false;
        }

        StartNext();
    }

    /// <summary>Starts no request during a wait. A wait that ends before the current one changes nothing.</summary>
    /// <param name="wait">The time from now to the earliest start of the next request.</param>
    internal void Hold(TimeSpan wait)
    {
        lock (_lock)
        {
            TimeSpan next = Elapsed() + wait;
            _next = next > _next ? next : _next;
        }
    }

    /// <summary>The time since the queue was created. A change of the phone's clock must not change a wait.</summary>
    private TimeSpan Elapsed()
    {
        return _time.GetElapsedTime(_created);
    }

    private void StartNext()
    {
        lock (_lock)
        {
            LinkedList<TaskCompletionSource> line = _requests.Count > 0 ? _requests : _covers;
            if (_isBusy || line.First is not LinkedListNode<TaskCompletionSource> first)
            {
                return;
            }

            TimeSpan wait = _next - Elapsed();
            if (wait > TimeSpan.Zero)
            {
                _ = _timer.Change(wait < LongestTimer ? wait : LongestTimer, Timeout.InfiniteTimeSpan);
                return;
            }

            line.Remove(first);
            _isBusy = true;
            first.Value.SetResult();
        }
    }

    private void Cancel(LinkedList<TaskCompletionSource> line, TaskCompletionSource turn, CancellationToken cancellationToken)
    {
        lock (_lock)
        {
            // A turn that already started is not in the line. Its request sees the same token.
            if (line.Remove(turn))
            {
                turn.SetCanceled(cancellationToken);
            }
        }
    }
}
