using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class CoverSettingsTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("folium-cover-settings-").FullName;

    private string SettingsPath => Path.Combine(_directory, "covers.json");

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheAnswerIsReadAgainAfterARestart(bool keepCovers)
    {
        CoverSettings settings = new(new CoverSettingsFile(SettingsPath));
        Assert.Equal((false, false), (settings.IsAnswered, settings.KeepsCovers));

        settings.Answer(keepCovers);

        CoverSettings restarted = new(new CoverSettingsFile(SettingsPath));
        Assert.Equal((true, keepCovers), (restarted.IsAnswered, restarted.KeepsCovers));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData(/*lang=json,strict*/ "{\"KeepCovers\":\"yes\"}")]
    public void ADamagedAnswerIsNoAnswer(string json)
    {
        File.WriteAllText(SettingsPath, json);

        Assert.Null(new CoverSettingsFile(SettingsPath).Read());
    }

    [Fact]
    public void OnlyAChangeOfTheSwitchIsAnAnswer()
    {
        CoverSettings settings = new(new CoverSettingsFile(SettingsPath)) { KeepsCovers = false };
        Assert.False(settings.IsAnswered);
        Assert.False(File.Exists(SettingsPath));

        settings.KeepsCovers = true;
        settings.KeepsCovers = false;
        Assert.Equal((true, false), (settings.IsAnswered, settings.KeepsCovers));
        Assert.False(new CoverSettingsFile(SettingsPath).Read());
    }

    [Fact]
    public void AnAnswerThatCannotBeWrittenAppliesUntilTheAppCloses()
    {
        CoverSettings settings = new(new CoverSettingsFile(Path.Combine(_directory, "missing", "covers.json")));

        settings.Answer(keepCovers: true);

        Assert.Equal((true, true), (settings.IsAnswered, settings.KeepsCovers));
    }
}
