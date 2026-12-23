namespace Folium.Updates;

/// <summary>The result of an update check.</summary>
/// <param name="Outcome">What the check found.</param>
/// <param name="Release">The newest release, when the check got one.</param>
public sealed record UpdateCheck(UpdateCheckOutcome Outcome, ReleaseInfo? Release = null);
