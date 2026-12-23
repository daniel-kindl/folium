namespace Folium.Updates;

/// <summary>What an update check found.</summary>
public enum UpdateCheckOutcome
{
    /// <summary>No check ran, because checks are off or none is due.</summary>
    NotDue = 0,

    /// <summary>The check did not get an answer that Folium can use.</summary>
    Failed = 1,

    /// <summary>No newer release exists.</summary>
    UpToDate = 2,

    /// <summary>The newest release is the version the user skipped.</summary>
    Skipped = 3,

    /// <summary>A newer release exists.</summary>
    Available = 4,
}
