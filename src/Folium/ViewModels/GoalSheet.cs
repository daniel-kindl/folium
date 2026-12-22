using System.Globalization;
using Folium.Books;

namespace Folium.ViewModels;

/// <summary>The question how many books the person wants to finish in a year.</summary>
public sealed class GoalSheet : ObservableModel
{
    internal GoalSheet(int year, int? goal)
    {
        Year = year;
        HasGoal = goal is not null;
        ValueText = goal?.ToString(CultureInfo.InvariantCulture) ?? "";
    }

    /// <summary>The question in the words of the sheet.</summary>
    public string Title => string.Create(CultureInfo.InvariantCulture, $"Books to finish in {Year}");

    /// <summary>True when the year already has a goal.</summary>
    public bool HasGoal { get; }

    /// <summary>The number in the field.</summary>
    public string ValueText
    {
        get;
        set
        {
            field = value ?? "";
            SetError("");
            Raise(nameof(ValueText));
        }
    }

    /// <summary>The message for a goal that cannot be saved. Empty when there is none.</summary>
    public string Error { get; private set; } = "";

    internal int Year { get; }

    /// <summary>The entered goal. Null when it is not a possible goal.</summary>
    internal int? Value => Number is int value && ReadingRules.IsGoal(Year, value) ? value : null;

    private int? Number => int.TryParse(ValueText, NumberStyles.None, CultureInfo.CurrentCulture, out int value) ? value : null;

    /// <summary>Changes the number and keeps it a possible goal.</summary>
    /// <param name="change">The number of books to add.</param>
    internal void Step(int change)
    {
        ValueText = Math.Clamp((Number ?? 0L) + change, 1, ReadingRules.MAXIMUM_GOAL).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Shows why the number is not a possible goal.</summary>
    internal void Reject()
    {
        SetError(string.Create(CultureInfo.InvariantCulture, $"Enter a number from 1 to {ReadingRules.MAXIMUM_GOAL}."));
    }

    /// <summary>Shows that the store did not save the goal.</summary>
    internal void Fail()
    {
        SetError("Folium could not save this goal.");
    }

    private void SetError(string message)
    {
        Error = message;
        Raise(nameof(Error));
    }
}
