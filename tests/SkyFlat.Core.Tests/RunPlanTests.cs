using SkyFlat.Core;

namespace SkyFlat.Core.Tests;

public class RunPlanTests
{
    static readonly Rig Hyper = new(1.9, 3.76, 0.75, 100, 0.5, 0, 1000);
    static readonly double Lat = 35.78, Lon = -78.64;
    static readonly DateTime Afternoon = new(2026, 12, 2, 20, 0, 0, DateTimeKind.Utc);
    static FilterDef[] Dual => new[] { new FilterDef("UVIR", FilterKind.Luminance), new FilterDef("H+O", FilterKind.HaOIII, 5), new FilterDef("S+O", FilterKind.SIIOIII, 5) };

    [Fact]
    public void TimelineIsOrderedAndNeverExceedsPlannedFlats()
    {
        var (steps, _) = Scheduler.Order(Hyper, 1, 10, Dual, true);
        var lines = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(10, 5, 1, 2), Lat, Lon, Afternoon);
        Assert.Equal(steps.Count, lines.Count);
        for (int i = 0; i < lines.Count; i++)
        {
            Assert.InRange(lines[i].Fits, 0, 15);
            Assert.True(lines[i].End >= lines[i].Start);
            if (i > 0) Assert.True(lines[i].Start >= lines[i - 1].End);
        }
        Assert.Contains(lines, l => l.Fits > 0);
    }

    [Fact]
    public void SlowerFilterChangeNeverAddsFlats()
    {
        var (steps, _) = Scheduler.Order(Hyper, 1, 10, Dual, true);
        int fast = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(5, 0, 1, 2), Lat, Lon, Afternoon).Sum(l => l.Fits);
        int slow = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(120, 60, 1, 2), Lat, Lon, Afternoon).Sum(l => l.Fits);
        Assert.True(slow <= fast);
    }

    [Fact]
    public void ExposureGrowsThroughADuskWindow()
    {
        var (steps, _) = Scheduler.Order(Hyper, 1, 10, new[] { new FilterDef("UVIR", FilterKind.Luminance) }, true);
        var l = RunPlan.Simulate(Hyper, 1, 10, steps, true, 40, new PlanTiming(0, 0, 0, 0), Lat, Lon, Afternoon).Single();
        Assert.True(l.Fits > 3);
        Assert.True(l.LastExposure >= l.FirstExposure);
    }

    [Fact]
    public void PastWindowIsReportedNotInvented()
    {
        var (steps, _) = Scheduler.Order(Hyper, 1, 10, Dual, true);
        // Sun at about -20 deg: every dusk window is over; a dusk plan must say so.
        var lines = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(), Lat, Lon, new DateTime(2026, 12, 3, 0, 30, 0, DateTimeKind.Utc));
        Assert.All(lines, l => Assert.Equal(0, l.Fits));
    }

    [Fact]
    public void DescribeListsEveryFilterInOrder()
    {
        var (steps, skipped) = Scheduler.Order(Hyper, 1, 10, Dual, true);
        var timing = new PlanTiming();
        var text = RunPlan.Describe(RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, timing, Lat, Lon, Afternoon), skipped, true, 20, 15, timing, TimeZoneInfo.Utc, Afternoon);
        foreach (var s in steps) Assert.Contains(s.Filter.Name, text);
        Assert.Contains("Dusk run", text);
    }

    [Fact]
    public void NowColumnShowsWindowStateNotAMeaninglessExposure()
    {
        var rows = Planner.Plan(Hyper, 1, 10, Dual, Lat, Lon, Afternoon, TimeZoneInfo.Utc); // Sun well above the windows
        Assert.All(rows, r => Assert.StartsWith("opens at", r.Now));
        var night = Planner.Plan(Hyper, 1, 10, Dual, Lat, Lon, new DateTime(2026, 12, 3, 1, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc);
        Assert.All(night, r => Assert.Equal("opens at", r.Now.Substring(0, 8))); // night, next is dawn: waits for the window again
    }

    [Fact]
    public void MeasuredTransitionsReplaceTheGeneralChangeTimeForThatPairOnly()
    {
        var (steps, _) = Scheduler.Order(Hyper, 1, 10, Dual, true);
        string a = steps[0].Filter.Name, b = steps[1].Filter.Name;
        var general = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(10, 0, 1, 2), Lat, Lon, Afternoon);
        var slowPair = new Dictionary<string, double> { [PlanTiming.Key(a, b)] = 100 };
        var withPair = RunPlan.Simulate(Hyper, 1, 10, steps, true, 15, new PlanTiming(10, 0, 1, 2, slowPair), Lat, Lon, Afternoon);
        Assert.Equal(general[0].Start, withPair[0].Start);                       // first change: no measured entry, general time
        Assert.True((withPair[1].Start - general[1].Start).TotalSeconds >= 85);  // a->b took 90 s longer
        Assert.Equal(10, new PlanTiming(10, 0, 1, 2, slowPair).ChangeFor(b, a)); // reverse pair not measured
    }
}