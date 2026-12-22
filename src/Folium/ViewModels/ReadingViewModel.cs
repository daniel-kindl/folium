using System.Diagnostics;
using System.Windows.Input;
using Folium.Books;
using Folium.Storage;

namespace Folium.ViewModels;

/// <summary>Changes the reading status and the progress of a book, asks for the finish date, and offers Undo.</summary>
/// <param name="library">The library that saves the changes.</param>
/// <param name="clock">The clock that gives the local date. Null uses the system clock.</param>
public sealed class ReadingViewModel(PersonalLibrary library, TimeProvider? clock = null) : ObservableModel
{
    private readonly PersonalLibrary _library = library ?? throw new ArgumentNullException(nameof(library));
    private readonly TimeProvider _clock = clock ?? TimeProvider.System;
    private Book? _previous;
    private Func<ReadingDate?, bool>? _addFinished;

    /// <summary>Opens the page question. The parameter is the book identifier.</summary>
    public ICommand OpenPageCommand => field ??= ForBook(OpenPage);

    /// <summary>Opens the question for the number of pages. The parameter is the book identifier.</summary>
    public ICommand OpenLengthCommand => field ??= ForBook(OpenLength);

    /// <summary>Opens the question for the start date. The parameter is the book identifier.</summary>
    public ICommand EditStartCommand => field ??= ForBook(EditStart);

    /// <summary>Opens the question for the finish date. The parameter is the book identifier.</summary>
    public ICommand EditFinishCommand => field ??= ForBook(EditFinish);

    /// <summary>Selects an answer to the date question. The parameter is a <see cref="DateChoice"/>.</summary>
    public ICommand ChooseDateCommand => field ??= Command(choice => Date?.Choose(choice));

    /// <summary>Saves the answer to the date question.</summary>
    public ICommand ConfirmDateCommand => field ??= Command(_ => ConfirmDate());

    /// <summary>Goes one page or one percent back.</summary>
    public ICommand StepBackCommand => field ??= Command(_ => Page?.Step(-1));

    /// <summary>Goes one page or one percent forward.</summary>
    public ICommand StepForwardCommand => field ??= Command(_ => Page?.Step(1));

    /// <summary>Saves the page.</summary>
    public ICommand SavePageCommand => field ??= Command(_ => SavePage());

    /// <summary>Opens the finish question from the page question.</summary>
    public ICommand FinishFromPageCommand => field ??= Command(_ => FinishFromPage());

    /// <summary>Saves the number of pages.</summary>
    public ICommand SaveLengthCommand => field ??= Command(_ => SaveLength());

    /// <summary>Closes the open question and saves nothing.</summary>
    public ICommand CloseSheetCommand => field ??= Command(_ => CloseSheet());

    /// <summary>Puts back the book from before the last change.</summary>
    public ICommand UndoCommand => field ??= Command(_ => Undo());

    /// <summary>Removes the Undo message.</summary>
    public ICommand EndUndoCommand => field ??= Command(_ => EndUndo());

    /// <summary>Raised after each saved change.</summary>
    public event EventHandler? LibraryChanged;

    /// <summary>The open date question. Null when it is closed.</summary>
    public DateSheet? Date { get; private set; }

    /// <summary>The open page question. Null when it is closed.</summary>
    public PageSheet? Page { get; private set; }

    /// <summary>The open question for the number of pages. Null when it is closed.</summary>
    public LengthSheet? Length { get; private set; }

    /// <summary>True when a question is open.</summary>
    public bool HasSheet => Date is not null || Page is not null || Length is not null;

    /// <summary>The message with Undo. Empty when there is nothing to undo.</summary>
    public string UndoMessage { get; private set; } = "";

    /// <summary>True when the last change can be undone.</summary>
    public bool HasUndo => _previous is not null;

    /// <summary>The message for a change that could not be saved. Empty when there is none.</summary>
    public string SaveError { get; private set; } = "";

    /// <summary>Changes the status. Finished first asks for the date. A missing book is ignored.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="status">The new reading status.</param>
    public void RequestStatus(Guid id, ReadingStatus status)
    {
        if (Find(id) is not Book book || book.Status == status)
        {
            return;
        }

        if (status == ReadingStatus.Finished)
        {
            ShowSheets(date: new DateSheet(id, Today));
            return;
        }

        _ = Save(book, () => _library.SetStatus(id, status), subject: "status");
    }

    /// <summary>Opens the question that changes the start date. A book to read has no dates and is ignored.</summary>
    /// <param name="id">The book identifier.</param>
    public void EditStart(Guid id)
    {
        if (Find(id) is Book book && book.Status != ReadingStatus.ToRead)
        {
            ShowSheets(date: new DateSheet(id, Today, DateQuestion.Started, book.StartedOn));
        }
    }

    /// <summary>Opens the question that changes the finish date. Only a finished book has one.</summary>
    /// <param name="id">The book identifier.</param>
    public void EditFinish(Guid id)
    {
        if (Find(id) is { Status: ReadingStatus.Finished } book)
        {
            ShowSheets(date: new DateSheet(id, Today, DateQuestion.Finished, book.FinishedOn));
        }
    }

    /// <summary>Opens the question that changes the finish date with one kind of answer selected.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="choice">The kind of answer.</param>
    internal void EditFinish(Guid id, DateChoice choice)
    {
        EditFinish(id);
        Date?.Choose(choice);
    }

    /// <summary>Changes the finish date of a finished book without a question.</summary>
    /// <param name="id">The book identifier.</param>
    /// <param name="date">The date. Null removes it.</param>
    /// <returns>The reason that the book cannot have this date. Empty when there is none.</returns>
    internal string SetFinish(Guid id, ReadingDate? date)
    {
        try
        {
            _ = Find(id) is Book book && SaveDate(DateQuestion.Finished, book, date);
            return "";
        }
        catch (ReadingInputException exception)
        {
            return DateSheet.Describe(exception.Problem, DateQuestion.Finished);
        }
    }

    /// <summary>Asks for the finish date of a book that is not saved yet.</summary>
    /// <param name="add">Saves the book with the date. Returns true when the book is saved.</param>
    internal void AskFinishOfNewBook(Func<ReadingDate?, bool> add)
    {
        ShowSheets(date: new DateSheet(Guid.Empty, Today));
        _addFinished = add;
    }

    /// <summary>Saves the answer to the date question. An invalid answer keeps the question open.</summary>
    public void ConfirmDate()
    {
        if (Date is not DateSheet sheet || !sheet.TryRead(out ReadingDate? date))
        {
            return;
        }

        try
        {
            if (SaveDate(sheet, date))
            {
                CloseSheet();
            }
        }
        catch (ReadingInputException exception)
        {
            sheet.Reject(exception.Problem);
        }
    }

    private bool SaveDate(DateSheet sheet, ReadingDate? date)
    {
        return _addFinished is not null
            ? _addFinished(date)
            : Find(sheet.BookId) is Book book && SaveDate(sheet.Question, book, date);
    }

    /// <summary>Opens the question for the number of pages.</summary>
    /// <param name="id">The book identifier.</param>
    public void OpenLength(Guid id)
    {
        if (Find(id) is Book book)
        {
            ShowSheets(length: new LengthSheet(book));
        }
    }

    /// <summary>Saves the number of pages. An invalid number keeps the question open.</summary>
    public void SaveLength()
    {
        if (Length is not LengthSheet sheet || Find(sheet.BookId) is not Book book)
        {
            return;
        }

        try
        {
            SaveLength(sheet, book);
        }
        catch (ReadingInputException)
        {
            sheet.Reject();
        }
    }

    private void SaveLength(LengthSheet sheet, Book book)
    {
        if (!sheet.TryRead(out int? pageCount))
        {
            sheet.Reject();
        }
        else if (Save(book, () => _library.SetPageCount(sheet.BookId, pageCount), canUndo: false))
        {
            CloseSheet();
        }
    }

    /// <summary>Opens the page question for a book that is being read.</summary>
    /// <param name="id">The book identifier.</param>
    public void OpenPage(Guid id)
    {
        if (Find(id) is { Status: ReadingStatus.Reading } book)
        {
            ShowSheets(page: new PageSheet(book));
        }
    }

    /// <summary>Saves the page. An invalid page keeps the question open.</summary>
    public void SavePage()
    {
        if (Page is PageSheet sheet && Find(sheet.BookId) is Book book)
        {
            SavePage(sheet, book);
        }
    }

    private void SavePage(PageSheet sheet, Book book)
    {
        if (sheet.Value is not int value)
        {
            sheet.Reject();
        }
        else if (Save(book, () => _library.SetProgress(sheet.BookId, value), canUndo: false))
        {
            CloseSheet();
        }
    }

    /// <summary>Opens the finish question from the page question.</summary>
    public void FinishFromPage()
    {
        if (Page is PageSheet sheet)
        {
            RequestStatus(sheet.BookId, ReadingStatus.Finished);
        }
    }

    /// <summary>Closes the open question and saves nothing.</summary>
    public void CloseSheet()
    {
        ShowSheets();
    }

    /// <summary>Puts back the status, dates, and progress from before the last change.</summary>
    public void Undo()
    {
        if (_previous is Book previous)
        {
            _ = Save(previous, () => _library.RestoreReading(previous), canUndo: false);
        }
    }

    /// <summary>Removes the Undo message. The saved change stays.</summary>
    public void EndUndo()
    {
        SetUndo(previous: null, "");
    }

    private DateOnly Today => DateOnly.FromDateTime(_clock.GetLocalNow().DateTime);

    private static RelayCommand Command(Action<object?> execute)
    {
        return new(execute, _ => true);
    }

    private static RelayCommand ForBook(Action<Guid> open)
    {
        return Command(id =>
        {
            if (id is Guid book)
            {
                open(book);
            }
        });
    }

    private static bool Removes(Book before, Book after)
    {
        return (before.StartedOn is not null && after.StartedOn is null)
            || (before.FinishedOn is not null && after.FinishedOn is null)
            || (before.Progress > 0 && !(after.Progress > 0));
    }

    private Book? Find(Guid id)
    {
        return _library.Books.FirstOrDefault(book => book.Id == id);
    }

    private bool Save(Book before, Func<Book> change, bool canUndo = true, string subject = "change")
    {
        try
        {
            Book after = change();
            SetError("");
            bool offersUndo = canUndo && Removes(before, after);
            SetUndo(offersUndo ? before : null, offersUndo ? $"{after.Title} is now {ReadingStatusText.Label(after.Status)}." : "");
            LibraryChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        catch (LibraryStoreException exception)
        {
            Trace.TraceError(exception.ToString());
            SetError($"Folium could not save this {subject}.");
            return false;
        }
    }

    private bool SaveDate(DateQuestion question, Book book, ReadingDate? date)
    {
        return question switch
        {
            DateQuestion.Finish => Save(book, () => _library.SetStatus(book.Id, ReadingStatus.Finished, date), subject: "status"),
            DateQuestion.Started => Save(book, () => _library.SetDates(book.Id, date, book.FinishedOn), canUndo: false),
            DateQuestion.Finished => Save(book, () => _library.SetDates(book.Id, book.StartedOn, date), canUndo: false),
            _ => throw new InvalidOperationException("The date question is not a defined value."),
        };
    }

    private void ShowSheets(DateSheet? date = null, PageSheet? page = null, LengthSheet? length = null)
    {
        _addFinished = null;
        Date = date;
        Page = page;
        Length = length;
        SetError("");
        Raise(nameof(Date), nameof(Page), nameof(Length), nameof(HasSheet));
    }

    private void SetUndo(Book? previous, string message)
    {
        _previous = previous;
        UndoMessage = message;
        Raise(nameof(UndoMessage), nameof(HasUndo));
    }

    private void SetError(string message)
    {
        SaveError = message;
        Raise(nameof(SaveError));
    }
}
