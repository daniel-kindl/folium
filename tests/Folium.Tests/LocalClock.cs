namespace Folium.Tests;

/// <summary>A stopped clock with a fixed local offset.</summary>
/// <param name="now">The time that the clock always gives.</param>
/// <param name="offset">The offset of the local time zone.</param>
internal sealed class LocalClock(DateTimeOffset now, TimeSpan offset) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", offset, "Test", "Test");

    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
