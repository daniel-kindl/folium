using System.Globalization;
using Folium.Books;
using Folium.Storage;
using Folium.ViewModels;

namespace Folium.Tests;

public sealed class StatsViewModelTests
{
    [Theory]
    [InlineData("2026-12-31T22:59:00Z", 2026, "1")]
    [InlineData("2026-12-31T23:01:00Z", 2027, "0")]
    [InlineData("2027-01-01T09:00:00Z", 2027, "0")]
    public void TheCurrentYearIsTheLocalYearOfThePhone(string now, int year, string count)
    {
        LocalClock clock = new(DateTimeOffset.Parse(now, CultureInfo.InvariantCulture), TimeSpan.FromHours(1));
        StatsViewModel stats = LibraryViewModel.Open(new TestStore([YearStatsTests.Finished("Dune", "2026-12-31")]), clock: clock).Stats!;

        Assert.Equal((year, count), (stats.Year, stats.CountText));
    }

    [Fact]
    public void APastYearWithOnlyAGoalCanBeShown()
    {
        StatsViewModel stats = Open(new() { [2024] = 5 }).Stats!;
        Assert.True(stats.HasYears);
        Assert.Equal("2026 True, 2024 False", string.Join(", ", stats.Years.Select(year => $"{year.Text} {year.IsSelected}")));

        stats.Select(2024);

        Assert.Equal(("2024", "Nothing finished in 2024", "5 fewer than your goal of 5"), (stats.YearText, stats.EmptyText, stats.GoalText));
        stats.OpenGoalCommand.Execute(parameter: null);
        stats.RemoveGoalCommand.Execute(parameter: null);
        Assert.Equal((2026, false, "Nothing finished in 2026 yet"), (stats.Year, stats.HasYears, stats.EmptyText));
    }

    [Fact]
    public void AYearThatLeftTheChoicesDoesNotComeBackByItself()
    {
        LocalClock clock = new(new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero), TimeSpan.Zero);
        PersonalLibrary library = new(new TestStore([], new() { [2024] = 5 }), clock);
        StatsViewModel stats = new(library, new ReadingViewModel(library, clock), clock);
        stats.Select(2024);
        library.SetGoal(2024, books: null);
        stats.Refresh();

        library.SetGoal(2024, books: 6);
        stats.Refresh();

        Assert.Equal((2026, true), (stats.Year, stats.HasYears));
    }

    [Theory]
    [InlineData(0, false, "", 0)]
    [InlineData(4, true, "2 more to reach your goal of 4", 50)]
    [InlineData(2, true, "You reached your goal of 2", 100)]
    [InlineData(1, true, "1 more than your goal of 1", 100)]
    public void TheGoalSaysHowFarItIs(int goal, bool hasGoal, string text, int percent)
    {
        StatsViewModel stats = Open(goal == 0 ? [] : new() { [2026] = goal }, YearStatsTests.Finished("Dune", "2026"), YearStatsTests.Finished("Emma", "2026-02-03")).Stats!;

        Assert.Equal((hasGoal, text, percent), (stats.HasGoal, stats.GoalText, stats.GoalPercent));
    }

    [Fact]
    public void TheGoalSheetSetsChangesAndRemovesTheGoal()
    {
        StatsViewModel stats = Open([]).Stats!;
        stats.OpenGoalCommand.Execute(parameter: null);
        Assert.Equal(("Books to finish in 2026", false, ""), (stats.GoalSheet!.Title, stats.GoalSheet.HasGoal, stats.GoalSheet.ValueText));

        stats.StepForwardCommand.Execute(parameter: null);
        stats.StepForwardCommand.Execute(parameter: null);
        stats.SaveGoalCommand.Execute(parameter: null);
        Assert.Null(stats.GoalSheet);
        Assert.Equal("2 more to reach your goal of 2", stats.GoalText);

        stats.OpenGoalCommand.Execute(parameter: null);
        Assert.Equal((true, "2"), (stats.GoalSheet!.HasGoal, stats.GoalSheet.ValueText));
        stats.CloseGoalCommand.Execute(parameter: null);
        Assert.True(stats.HasGoal);

        stats.OpenGoalCommand.Execute(parameter: null);
        stats.RemoveGoalCommand.Execute(parameter: null);
        Assert.Equal((false, null), (stats.HasGoal, stats.GoalSheet));
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("1000")]
    [InlineData("1.5")]
    [InlineData("-3")]
    [InlineData("many")]
    public void AnImpossibleGoalKeepsTheQuestionOpen(string typed)
    {
        StatsViewModel stats = Open(new() { [2026] = 12 }).Stats!;
        stats.OpenGoalCommand.Execute(parameter: null);
        stats.GoalSheet!.ValueText = typed;

        stats.SaveGoalCommand.Execute(parameter: null);

        Assert.Equal("Enter a number from 1 to 999.", stats.GoalSheet.Error);
        Assert.Equal("12 more to reach your goal of 12", stats.GoalText);
        stats.GoalSheet.ValueText = "13";
        Assert.Equal("", stats.GoalSheet.Error);
    }

    [Fact]
    public void TheStepsStayInTheRange()
    {
        StatsViewModel stats = Open(new() { [2026] = 999 }).Stats!;
        stats.OpenGoalCommand.Execute(parameter: null);
        stats.StepForwardCommand.Execute(parameter: null);
        Assert.Equal("999", stats.GoalSheet!.ValueText);

        stats.GoalSheet.ValueText = "2";
        stats.StepBackCommand.Execute(parameter: null);
        stats.StepBackCommand.Execute(parameter: null);
        Assert.Equal("1", stats.GoalSheet.ValueText);

        stats.GoalSheet.ValueText = "1000";
        stats.StepBackCommand.Execute(parameter: null);
        Assert.Equal("999", stats.GoalSheet.ValueText);
    }

    [Fact]
    public void AStoreThatFailsKeepsTheOldGoalAndTheQuestion()
    {
        TestStore store = new([], new() { [2026] = 12 });
        StatsViewModel stats = OpenStore(store).Stats!;
        stats.OpenGoalCommand.Execute(parameter: null);
        stats.GoalSheet!.ValueText = "20";
        store.Fails = true;

        stats.SaveGoalCommand.Execute(parameter: null);

        Assert.Equal(("Folium could not save this goal.", "20"), (stats.GoalSheet!.Error, stats.GoalSheet.ValueText));
        Assert.Equal("12 more to reach your goal of 12", stats.GoalText);
    }

    [Fact]
    public void BackClosesTheGoalThenTheDatesThenTheStats()
    {
        LibraryViewModel library = Open([], YearStatsTests.Finished("Dune", "2025"), YearStatsTests.Finished("Emma", finishedOn: null));
        library.ShowStatsCommand.Execute(parameter: null);
        library.Stats!.Select(2025);
        library.OpenDatesCommand.Execute(parameter: null);
        Assert.Equal((true, "Add finish dates", false), (library.ShowDates, library.Heading, library.ShowTabBar));

        library.Stats.Dates!.Rows[0].OtherYearCommand.Execute(parameter: null);
        Assert.True(library.GoBack());
        Assert.Equal((false, true), (library.Reading!.HasSheet, library.ShowDates));

        Assert.True(library.GoBack());
        Assert.Equal((true, 2025), (library.ShowStats, library.Stats.Year));

        library.Stats.OpenGoalCommand.Execute(parameter: null);
        Assert.True(library.GoBack());
        Assert.Equal((null, true, 2025), (library.Stats.GoalSheet, library.ShowStats, library.Stats.Year));

        library.Stats.OpenGoalCommand.Execute(parameter: null);
        library.SelectLibraryCommand.Execute(parameter: null);
        Assert.Null(library.Stats.GoalSheet);
        library.ShowStatsCommand.Execute(parameter: null);
        Assert.Equal(2026, library.Stats.Year);
        Assert.True(library.GoBack());
        Assert.True(library.ShowLibrary);
    }

    [Fact]
    public void ADateFromTheListChangesTheCountsAndTheBookStaysInTheList()
    {
        LibraryViewModel library = OpenDates(YearStatsTests.Finished("Emma", finishedOn: null), YearStatsTests.Finished("Dune", finishedOn: null));
        StatsViewModel stats = library.Stats!;
        Assert.Equal("2 finished books have no date", stats.UndatedText);
        Assert.Equal(["Dune", "Emma"], stats.Dates!.Rows.Select(row => row.Title), StringComparer.Ordinal);
        FinishDateRow dune = stats.Dates.Rows[0];

        dune.ThisYearCommand.Execute(parameter: null);

        Assert.Equal(("1", "1 finished book has no date"), (stats.CountText, stats.UndatedText));
        Assert.Equal((true, "Dune, 2026, selected", "Dune, 2025"), (dune.IsThisYear, dune.ThisYearName, dune.LastYearName));
        Assert.Equal(2, stats.Dates.Rows.Count);

        dune.LastYearCommand.Execute(parameter: null);
        Assert.Equal((false, true, "0"), (dune.IsThisYear, dune.IsLastYear, stats.CountText));

        dune.LastYearCommand.Execute(parameter: null);
        Assert.Equal((false, "2 finished books have no date"), (dune.IsLastYear, stats.UndatedText));
    }

    [Fact]
    public void TheListAsksForAnotherYearOrADay()
    {
        LibraryViewModel library = OpenDates(YearStatsTests.Finished("Dune", finishedOn: null));
        FinishDateRow row = Assert.Single(library.Stats!.Dates!.Rows);

        row.OtherYearCommand.Execute(parameter: null);
        Assert.Equal(DateChoice.Year, library.Reading!.Date!.Choice);
        library.Reading.Date.YearText = "2019";
        library.Reading.ConfirmDate();
        Assert.Equal((true, "2019", "Exact date"), (row.IsOtherYear, row.OtherYearLabel, row.DayLabel));

        row.DayCommand.Execute(parameter: null);
        Assert.Equal(DateChoice.Day, library.Reading.Date!.Choice);
        library.Reading.Date.Day = new DateOnly(2026, 5, 14);
        library.Reading.ConfirmDate();
        Assert.Equal((true, false, "Other year", "14 May 2026", "1"), (row.IsDay, row.IsOtherYear, row.OtherYearLabel, row.DayLabel, library.Stats.CountText));
    }

    [Fact]
    public void AYearBeforeTheStartShowsTheReasonAtTheBook()
    {
        LibraryViewModel library = OpenDates(YearStatsTests.Finished("Dune", finishedOn: null) with { StartedOn = ReadingDate.ForYear(2026) });
        FinishDateRow row = Assert.Single(library.Stats!.Dates!.Rows);

        row.LastYearCommand.Execute(parameter: null);
        Assert.Equal(("This is before the day you started.", false), (row.Error, row.IsLastYear));

        row.ThisYearCommand.Execute(parameter: null);
        Assert.Equal(("", true), (row.Error, row.IsThisYear));
    }

    [Fact]
    public void AStoreThatFailsDoesNotSelectTheYear()
    {
        TestStore store = new([YearStatsTests.Finished("Dune", finishedOn: null)]);
        LibraryViewModel library = OpenStore(store);
        library.ShowStatsCommand.Execute(parameter: null);
        library.OpenDatesCommand.Execute(parameter: null);
        store.Fails = true;

        FinishDateRow row = Assert.Single(library.Stats!.Dates!.Rows);
        row.ThisYearCommand.Execute(parameter: null);

        Assert.Equal((false, "0", "Folium could not save this change."), (row.IsThisYear, library.Stats.CountText, library.SaveError));
    }

    [Fact]
    public void TheDetailsAreInWords()
    {
        StatsViewModel stats = Open([], YearStatsTests.Finished("Dune", "2026-01-02", 1200), YearStatsTests.Finished("Emma", "2026", 454), YearStatsTests.Finished("Circe", "2026")).Stats!;

        Assert.Equal(("1,654", "Dune", "longest, 1,200 pages"), (stats.PagesText, stats.LongestTitle, stats.LongestLabel));
        Assert.Equal(("1 book has no page count", "2 books have only a year: Circe, Emma", ""), (stats.WithoutPagesText, stats.WithoutMonthText, stats.UndatedText));
        Assert.Equal("Finished by month: January 1, February 0, March 0, April 0, May 0, June 0, July 0, August 0, September 0, October 0, November 0, December 0", stats.MonthsText);
        Assert.Equal("JFMAMJJASOND", string.Concat(stats.Months.Select(month => month.Letter)));
    }

    [Fact]
    public void NoPageCountShowsNoPagesAndNoNumberOfMissingOnes()
    {
        StatsViewModel stats = Open([], YearStatsTests.Finished("Dune", "2026")).Stats!;

        Assert.Equal((false, ""), (stats.HasPages, stats.WithoutPagesText));
    }

    private static LibraryViewModel OpenDates(params Book[] books)
    {
        LibraryViewModel library = Open([], books);
        library.ShowStatsCommand.Execute(parameter: null);
        library.OpenDatesCommand.Execute(parameter: null);
        return library;
    }

    private static LibraryViewModel Open(Dictionary<int, int> goals, params Book[] books)
    {
        return OpenStore(new TestStore(books, goals));
    }

    private static LibraryViewModel OpenStore(TestStore store)
    {
        return LibraryViewModel.Open(store, clock: new LocalClock(new(2026, 12, 22, 9, 0, 0, TimeSpan.Zero), TimeSpan.Zero));
    }

    private sealed class TestStore(Book[] books, Dictionary<int, int>? goals = null) : IBookStore
    {
        private LibrarySnapshot _snapshot = new(books, [], goals ?? []);

        public bool Fails { get; set; }

        public LibrarySnapshot Read()
        {
            return _snapshot;
        }

        public void Replace(LibrarySnapshot snapshot)
        {
            _snapshot = Fails ? throw new LibraryStoreException("The store is full.") : snapshot;
        }
    }
}
