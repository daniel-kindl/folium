namespace Folium.ViewModels;

/// <summary>The answers to the question when a person finished a book.</summary>
public enum FinishChoice
{
    /// <summary>The book was finished today.</summary>
    Today = 0,

    /// <summary>The book was finished yesterday.</summary>
    Yesterday = 1,

    /// <summary>The person chooses the day.</summary>
    Day = 2,

    /// <summary>The person knows only the year.</summary>
    Year = 3,

    /// <summary>The person does not know the date.</summary>
    Unknown = 4,
}
