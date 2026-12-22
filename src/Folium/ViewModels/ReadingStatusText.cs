using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The words and the command tokens for each reading status.</summary>
internal static class ReadingStatusText
{
    internal static string Label(ReadingStatus status)
    {
        return status switch
        {
            ReadingStatus.ToRead => "To read",
            ReadingStatus.Reading => "Reading",
            ReadingStatus.Finished => "Finished",
            _ => throw new ArgumentOutOfRangeException(nameof(status), "The reading status is not a defined value."),
        };
    }

    internal static bool TryParse(string token, out ReadingStatus status)
    {
        switch (token)
        {
            case "to-read":
                status = ReadingStatus.ToRead;
                return true;
            case "reading":
                status = ReadingStatus.Reading;
                return true;
            case "finished":
                status = ReadingStatus.Finished;
                return true;
            default:
                status = default;
                return false;
        }
    }
}
