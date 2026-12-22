namespace Folium.Tests;

/// <summary>A stopped clock with a fixed local offset.</summary>
internal sealed class LocalClock(DateTimeOffset now, TimeSpan offset) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("Test", offset, "Test", "Test");

    public override DateTimeOffset GetUtcNow()
    {
        return now;
    }
}
