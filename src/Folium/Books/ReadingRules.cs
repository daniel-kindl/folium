namespace Folium.Books;

/// <summary>The rules that connect the reading status, the progress, the page count, and the dates of a book.</summary>
internal static class ReadingRules
{
    /// <summary>The largest goal for a year.</summary>
    public const int MAXIMUM_GOAL = 999;

    private const int MAXIMUM_PAGE_COUNT = 99_999;
    private const int FULL_PERCENT = 100;

    /// <summary>True when the reading values can be stored. A date in the future is valid here, because the clock can be wrong.</summary>
    /// <param name="book">The book to check.</param>
    public static bool IsStorable(Book book)
    {
        return IsPageCount(book.PageCount) && HasValidProgress(book) && HasValidDates(book);
    }

    public static bool IsGoal(int year, int books)
    {
        return ReadingDate.IsValidYear(year) && books is >= 1 and <= MAXIMUM_GOAL;
    }

    public static Book WithStatus(Book book, ReadingStatus status, ReadingDate? finishedOn, DateOnly today)
    {
        if (finishedOn is not null && status != ReadingStatus.Finished)
        {
            throw new ReadingInputException(ReadingInputProblem.DateNotAllowed);
        }

        // A start date that a wrong clock set must not block the change, so only the entered date is checked.
        RequireNotAfter(finishedOn, today);
        Book updated = book.Status == status
            ? book with { FinishedOn = finishedOn ?? book.FinishedOn }
            : Move(book, status, finishedOn, today);
        RequireDates(updated);
        return updated;
    }

    public static Book WithProgress(Book book, int progress)
    {
        Book updated = book with { Progress = progress };
        return HasValidProgress(updated) ? updated : throw new ReadingInputException(ReadingInputProblem.ProgressOutOfRange);
    }

    public static Book WithPageCount(Book book, int? pageCount)
    {
        return IsPageCount(pageCount)
            ? book with { PageCount = pageCount, Progress = Convert(book, pageCount) }
            : throw new ReadingInputException(ReadingInputProblem.PageCountOutOfRange);
    }

    public static Book WithDates(Book book, ReadingDate? startedOn, ReadingDate? finishedOn, DateOnly today)
    {
        Book updated = book with { StartedOn = startedOn, FinishedOn = finishedOn };
        RequireNotAfter(startedOn == book.StartedOn ? null : startedOn, today);
        RequireNotAfter(finishedOn == book.FinishedOn ? null : finishedOn, today);
        RequireDates(updated);
        return updated;
    }

    /// <summary>The whole percentage, rounded down. A finished book is at 100, and a book to read is at 0.</summary>
    /// <param name="book">The book to measure.</param>
    public static int Percent(Book book)
    {
        return (book.Status, book.Progress, book.PageCount) switch
        {
            (ReadingStatus.Finished, _, _) => FULL_PERCENT,
            (_, int page, int pageCount) => page * FULL_PERCENT / pageCount,
            (_, int percent, null) => percent,
            _ => 0,
        };
    }

    private static Book Move(Book book, ReadingStatus status, ReadingDate? finishedOn, DateOnly today)
    {
        return status switch
        {
            ReadingStatus.ToRead => book with { Status = status, Progress = null, StartedOn = null, FinishedOn = null },
            ReadingStatus.Reading => book with
            {
                Status = status,
                Progress = 0,
                StartedOn = book.Status == ReadingStatus.ToRead ? ReadingDate.ForDay(today) : book.StartedOn,
                FinishedOn = null,
            },
            ReadingStatus.Finished => book with { Status = status, Progress = null, FinishedOn = finishedOn },
            _ => throw new ArgumentOutOfRangeException(nameof(status), "The reading status is not a defined value."),
        };
    }

    private static int? Convert(Book book, int? pageCount)
    {
        return (book.Progress, pageCount) switch
        {
            (null, _) => null,
            (_, null) => Percent(book),
            (int progress, int after) => book.PageCount is null
                ? (int)Math.Round(progress * after / (double)FULL_PERCENT, MidpointRounding.AwayFromZero)
                : Math.Min(progress, after),
        };
    }

    /// <summary>True when a book can have this page count. A book can also have none.</summary>
    /// <param name="pageCount">The page count, or null.</param>
    internal static bool IsPageCount(int? pageCount)
    {
        return pageCount is null or (>= 1 and <= MAXIMUM_PAGE_COUNT);
    }

    private static bool HasValidProgress(Book book)
    {
        return book.Status == ReadingStatus.Reading
            ? book.Progress >= 0 && book.Progress <= (book.PageCount ?? FULL_PERCENT)
            : book.Progress is null;
    }

    private static bool HasValidDates(Book book)
    {
        return AllowsDates(book) && FinishFollowsStart(book);
    }

    private static bool AllowsDates(Book book)
    {
        return (book.StartedOn is null || book.Status != ReadingStatus.ToRead)
            && (book.FinishedOn is null || book.Status == ReadingStatus.Finished);
    }

    private static bool FinishFollowsStart(Book book)
    {
        return book.StartedOn is null || book.FinishedOn?.CanFollow(book.StartedOn) != false;
    }

    private static void RequireNotAfter(ReadingDate? entered, DateOnly today)
    {
        if (entered?.IsAfter(today) == true)
        {
            throw new ReadingInputException(ReadingInputProblem.DateInFuture);
        }
    }

    private static void RequireDates(Book book)
    {
        if (!AllowsDates(book))
        {
            throw new ReadingInputException(ReadingInputProblem.DateNotAllowed);
        }

        if (!FinishFollowsStart(book))
        {
            throw new ReadingInputException(ReadingInputProblem.FinishBeforeStart);
        }
    }
}
