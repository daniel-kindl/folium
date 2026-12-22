using Folium.Books;

namespace Folium.Storage;

/// <summary>One yearly goal in the library file and in the backup.</summary>
internal sealed class StoredGoal
{
    public int Year { get; set; }

    public int Books { get; set; }

    /// <summary>Converts the goals for storage. Returns false when a goal breaks a stored rule.</summary>
    /// <param name="goals">The number of books, by year.</param>
    /// <param name="stored">The goals in year order.</param>
    internal static bool TryStore(IReadOnlyDictionary<int, int> goals, out List<StoredGoal?> stored)
    {
        stored = [.. goals.OrderBy(goal => goal.Key).Select(goal => new StoredGoal { Year = goal.Key, Books = goal.Value })];
        return goals.All(goal => ReadingRules.IsGoal(goal.Key, goal.Value));
    }

    /// <summary>Reads stored goals. Returns false when the list is absent or a goal breaks a stored rule.</summary>
    /// <param name="stored">The stored list.</param>
    /// <param name="goals">The number of books, by year.</param>
    internal static bool TryRead(IReadOnlyList<StoredGoal?>? stored, out Dictionary<int, int> goals)
    {
        goals = [];
        if (stored is null)
        {
            return false;
        }

        foreach (StoredGoal? goal in stored)
        {
            if (goal is null || !ReadingRules.IsGoal(goal.Year, goal.Books) || !goals.TryAdd(goal.Year, goal.Books))
            {
                return false;
            }
        }

        return true;
    }
}
