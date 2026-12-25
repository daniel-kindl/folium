using Folium.Updates;

namespace Folium.Tests;

public sealed class UpdateSettingsDuringCheckTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(year: 2026, month: 12, day: 26, hour: 9, minute: 0, second: 0, offset: TimeSpan.Zero);
    private static readonly SemVersion Newest = new(0, 5, 0);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("folium-updates-");
    private readonly HeldSource _source = new();
    private readonly UpdateSettingsFile _file;
    private readonly UpdateCheckService _checks;

    public UpdateSettingsDuringCheckTests()
    {
        _file = new UpdateSettingsFile(Path.Combine(_directory.FullName, "updates.json"));
        _checks = new UpdateCheckService(_source, _file, () => Now);
    }

    public void Dispose()
    {
        _directory.Delete(recursive: true);
    }

    [Fact]
    public async Task ChecksTurnedOffDuringACheckStayOff()
    {
        UpdateCheck check = await CheckWhileAsync(() => _checks.SetEnabled(enabled: false));

        Assert.Equal(new UpdateSettings(ChecksEnabled: false, LastCheck: Now), _file.Read());
        Assert.Equal(UpdateCheckOutcome.Available, check.Outcome);
    }

    [Fact]
    public async Task AVersionSkippedDuringACheckStaysSkipped()
    {
        UpdateCheck check = await CheckWhileAsync(() => _checks.Skip(Newest));

        Assert.Equal(new UpdateSettings(LastCheck: Now, SkippedVersion: "0.5.0"), _file.Read());
        Assert.Equal(UpdateCheckOutcome.Skipped, check.Outcome);
    }

    private async Task<UpdateCheck> CheckWhileAsync(Action change)
    {
        Task<UpdateCheck> check = _checks.CheckAsync("0.4.0", force: true, TestContext.Current.CancellationToken);
        await _source.Started.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken).ConfigureAwait(true);
        change();
        _source.Answer.SetResult(new ReleaseInfo(Newest, new Uri("https://example.test/folium.apk"), 100, "Notes", new Uri("https://example.test/release")));
        return await check.ConfigureAwait(true);
    }

    private sealed class HeldSource : IReleaseSource
    {
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource<ReleaseInfo?> Answer { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<ReleaseInfo?> GetLatestAsync(CancellationToken cancellationToken)
        {
            Started.SetResult();
            return Answer.Task.WaitAsync(cancellationToken);
        }
    }
}
