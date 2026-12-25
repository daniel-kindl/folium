namespace Folium.Updates;

/// <summary>Checks GitHub releases and applies the update offer policy.</summary>
/// <param name="source">The release metadata source.</param>
/// <param name="settingsFile">The private update settings file.</param>
/// <param name="clock">The clock used to apply the 24-hour policy.</param>
public sealed class UpdateCheckService(IReleaseSource source, UpdateSettingsFile settingsFile, Func<DateTimeOffset>? clock = null)
{
    private static readonly SemaphoreSlim CheckGate = new(1, 1);
    private readonly Lock _settingsLock = new();
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    /// <summary>Reads the newest release when a check is due, and says whether to offer it.</summary>
    /// <param name="currentVersion">The installed app version.</param>
    /// <param name="force">Whether a user started the check manually.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public async Task<UpdateCheck> CheckAsync(string currentVersion, bool force, CancellationToken cancellationToken)
    {
        await CheckGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            DateTimeOffset checkedAt = _clock();
            if (!UpdatePolicy.IsCheckDue(Settings, checkedAt, force))
            {
                return new UpdateCheck(UpdateCheckOutcome.NotDue);
            }

            ReleaseInfo? release = await source.GetLatestAsync(cancellationToken).ConfigureAwait(false);
            UpdateSettings settings;
            try
            {
                // The person can change the settings while the request runs.
                settings = Change(saved => saved with { LastCheck = checkedAt });
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return new UpdateCheck(UpdateCheckOutcome.Failed);
            }

            return new UpdateCheck(UpdatePolicy.Outcome(release, currentVersion, settings.SkippedVersion), release);
        }
        finally
        {
            _ = CheckGate.Release();
        }
    }

    /// <summary>Stores the version the user chose to skip.</summary>
    /// <param name="version">The release version.</param>
    public void Skip(SemVersion version)
    {
        _ = Change(saved => saved with { SkippedVersion = version.ToString() });
    }

    /// <summary>Changes automatic update checks.</summary>
    /// <param name="enabled">Whether automatic checks must run.</param>
    public void SetEnabled(bool enabled)
    {
        _ = Change(saved => saved with { ChecksEnabled = enabled });
    }

    /// <summary>Returns the current preferences.</summary>
    public UpdateSettings Settings => settingsFile.Read();

    private UpdateSettings Change(Func<UpdateSettings, UpdateSettings> change)
    {
        lock (_settingsLock)
        {
            UpdateSettings changed = change(settingsFile.Read());
            settingsFile.Write(changed);
            return changed;
        }
    }
}
