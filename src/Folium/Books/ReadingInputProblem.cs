namespace Folium.Books;

/// <summary>The reason that reading details cannot be saved.</summary>
public enum ReadingInputProblem
{
    /// <summary>The page count is not from 1 to 99,999.</summary>
    PageCountOutOfRange = 0,

    /// <summary>The page or percentage is outside the book, or the book is not being read.</summary>
    ProgressOutOfRange = 1,

    /// <summary>The date is after today.</summary>
    DateInFuture = 2,

    /// <summary>The finish date is before the start date.</summary>
    FinishBeforeStart = 3,

    /// <summary>The reading status does not have this date.</summary>
    DateNotAllowed = 4,
}
