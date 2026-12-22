namespace Folium.Books;

/// <summary>The reading details do not follow the rules for the book.</summary>
public sealed class ReadingInputException : Exception
{
    /// <summary>Creates an exception for reading details.</summary>
    public ReadingInputException() { }

    /// <summary>Creates an exception for reading details.</summary>
    /// <param name="message">The failure message.</param>
    public ReadingInputException(string message) : base(message) { }

    /// <summary>Creates an exception for reading details.</summary>
    /// <param name="message">The failure message.</param>
    /// <param name="innerException">The cause of the exception.</param>
    public ReadingInputException(string message, Exception innerException) : base(message, innerException) { }

    /// <summary>Creates an exception for one problem.</summary>
    /// <param name="problem">The reason that the details cannot be saved.</param>
    public ReadingInputException(ReadingInputProblem problem) : base($"The reading details are not valid: {problem}.")
    {
        Problem = problem;
    }

    /// <summary>The reason that the details cannot be saved.</summary>
    public ReadingInputProblem Problem { get; }
}
