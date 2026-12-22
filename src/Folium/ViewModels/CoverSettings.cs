using System.Diagnostics;
using Folium.Storage;

namespace Folium.ViewModels;

/// <summary>Whether Folium keeps the covers of new books on the device.</summary>
public sealed class CoverSettings : ObservableModel
{
    private readonly CoverSettingsFile? _file;
    private bool? _answer;

    /// <summary>Reads the saved answer.</summary>
    /// <param name="file">The settings file. Null keeps the answer in memory.</param>
    internal CoverSettings(CoverSettingsFile? file)
    {
        _file = file;
        _answer = file?.Read();
    }

    /// <summary>True when the person answered the question or used the setting.</summary>
    public bool IsAnswered => _answer is not null;

    /// <summary>True when covers are kept. A change counts as the answer. The same value again does not, because a binding can write it back.</summary>
    public bool KeepsCovers
    {
        get => _answer == true;
        set
        {
            if (value != KeepsCovers)
            {
                Answer(value);
            }
        }
    }

    /// <summary>Saves the answer. When the file cannot be written, the answer applies until Folium closes.</summary>
    /// <param name="keepCovers">True when covers are kept.</param>
    internal void Answer(bool keepCovers)
    {
        _answer = keepCovers;
        Raise(nameof(IsAnswered), nameof(KeepsCovers));
        try
        {
            _file?.Write(keepCovers);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Trace.TraceError(exception.ToString());
        }
    }
}
