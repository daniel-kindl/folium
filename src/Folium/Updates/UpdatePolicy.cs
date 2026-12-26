namespace Folium.Updates;

/// <summary>Applies update timing and offer rules.</summary>
public static class UpdatePolicy
{
    /// <summary>Returns whether an automatic or forced release check must run.</summary>
    /// <param name="settings">The update preferences.</param>
    /// <param name="now">The current time.</param>
    /// <param name="force">Whether a user started the check manually.</param>
    public static bool IsCheckDue(UpdateSettings settings, DateTimeOffset now, bool force = false)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return force || (settings.ChecksEnabled
            && (settings.LastCheck is not DateTimeOffset lastCheck || !IsRecent(now - lastCheck)));
    }

    private static bool IsRecent(TimeSpan age)
    {
        // A wrong clock can store a check in the future. It must not stop the daily check until that date.
        return age >= TimeSpan.Zero && age < TimeSpan.FromHours(24);
    }

    /// <summary>Compares the newest release with the installed and skipped versions.</summary>
    /// <param name="release">The newest release, or null when the check failed.</param>
    /// <param name="currentVersion">The installed version.</param>
    /// <param name="skippedVersion">The version the user skipped.</param>
    public static UpdateCheckOutcome Outcome(ReleaseInfo? release, string currentVersion, string? skippedVersion)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currentVersion);
        if (release is null)
        {
            return UpdateCheckOutcome.Failed;
        }

        bool isNewer = release.Version.CompareTo(SemVersion.Parse(currentVersion)) > 0;
        bool isSkipped = string.Equals(release.Version.ToString(), skippedVersion, StringComparison.Ordinal);
        return (isNewer, isSkipped) switch
        {
            (false, _) => UpdateCheckOutcome.UpToDate,
            (true, true) => UpdateCheckOutcome.Skipped,
            (true, false) => UpdateCheckOutcome.Available,
        };
    }
}
