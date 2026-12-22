namespace Folium.ViewModels;

/// <summary>The reason that Folium asks for a date.</summary>
public enum DateQuestion
{
    /// <summary>The person finishes the book, and the answer also changes the status.</summary>
    Finish = 0,

    /// <summary>The person changes the start date.</summary>
    Started = 1,

    /// <summary>The person changes the finish date of a finished book.</summary>
    Finished = 2,
}
