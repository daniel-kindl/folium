using System.Diagnostics;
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

    /// <summary>Raised after each saved change.</summary>
    public event EventHandler? LibraryChanged;

    /// <summary>The open finish question. Null when it is closed.</summary>
    public FinishSheet? Finish { get; private set; }

    /// <summary>The open page question. Null when it is closed.</summary>
    public PageSheet? Page { get; private set; }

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
            ShowSheets(new FinishSheet(id, DateOnly.FromDateTime(_clock.GetLocalNow().DateTime)), page: null);
            return;
        }

        _ = Save(book, () => _library.SetStatus(id, status));
    }

    /// <summary>Saves the answer to the finish question. An invalid answer keeps the question open.</summary>
    public void ConfirmFinish()
    {
        if (Finish is not FinishSheet sheet || Find(sheet.BookId) is not Book book || !sheet.TryRead(out ReadingDate? date))
        {
            return;
        }

        try
        {
            if (Save(book, () => _library.SetStatus(sheet.BookId, ReadingStatus.Finished, date)))
            {
                CloseSheet();
            }
        }
        catch (ReadingInputException exception)
        {
            sheet.Reject(exception.Problem);
        }
    }

    /// <summary>Opens the page question for a book that is being read.</summary>
    /// <param name="id">The book identifier.</param>
    public void OpenPage(Guid id)
    {
        if (Find(id) is { Status: ReadingStatus.Reading } book)
        {
            ShowSheets(finish: null, new PageSheet(book));
        }
    }

    /// <summary>Saves the page. An invalid page keeps the question open.</summary>
    public void SavePage()
    {
        if (Page is not PageSheet sheet || Find(sheet.BookId) is not Book book)
        {
            return;
        }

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
        ShowSheets(finish: null, page: null);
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

    private bool Save(Book before, Func<Book> change, bool canUndo = true)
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
            SetError("Folium could not save this change.");
            return false;
        }
    }

    private void ShowSheets(FinishSheet? finish, PageSheet? page)
    {
        Finish = finish;
        Page = page;
        SetError("");
        Raise(nameof(Finish), nameof(Page));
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
