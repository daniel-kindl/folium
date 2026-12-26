namespace Folium.Tests;

/// <summary>A clock that moves only when a test moves it. Due timers run during the move.</summary>
internal sealed class ManualClock : TimeProvider
{
    private readonly List<ManualTimer> _timers = [];
    private DateTimeOffset _now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private TimeSpan _elapsed;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override DateTimeOffset GetUtcNow()
    {
        return _now;
    }

    public override long GetTimestamp()
    {
        return _elapsed.Ticks;
    }

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ManualTimer timer = new(this, () => callback(state));
        _ = timer.Change(dueTime, period);
        _timers.Add(timer);
        return timer;
    }

    /// <summary>Moves the time and runs each timer that is due.</summary>
    /// <param name="time">How far to move.</param>
    public void Move(TimeSpan time)
    {
        _now += time;
        _elapsed += time;
        foreach (ManualTimer timer in _timers.ToArray())
        {
            timer.RunWhenDue(_elapsed);
        }
    }

    /// <summary>Sets the clock of the phone to another time. No time passes, so no timer runs.</summary>
    /// <param name="change">The difference to the shown time.</param>
    public void Set(TimeSpan change)
    {
        _now += change;
    }

    private sealed class ManualTimer(ManualClock clock, Action run) : ITimer
    {
        private TimeSpan? _due;

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _due = dueTime == Timeout.InfiniteTimeSpan ? null : clock._elapsed + dueTime;
            return true;
        }

        public void RunWhenDue(TimeSpan elapsed)
        {
            if (_due <= elapsed)
            {
                _due = null;
                run();
            }
        }

        public void Dispose()
        {
            _due = null;
        }

        public ValueTask DisposeAsync()
        {
            _due = null;
            return ValueTask.CompletedTask;
        }
    }
}
