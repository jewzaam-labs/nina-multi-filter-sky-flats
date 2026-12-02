using SkyFlat.Core;

namespace SkyFlat.Core.Tests;

public class ModelTests
{
    // Research worked example: f/6, no obstruction, 0.9 throughput, gain 100, 50 % fill, Paranal pressure.
    static readonly Rig Example = new(6, 3.76, 0.9, 100, 0.5, 0, 743);
    static readonly Passband L = new(552.5, 265, 0.95), Ha7 = new(656.3, 7, 0.9);

    [Theory]
    [InlineData(-5.0, 1.7)]
    [InlineData(-6.0, 6.4)]
    [InlineData(-4.0, 0.59)]
    public void LuminanceMatchesResearchTable(double h, double expected) =>
        Assert.InRange(Model.Exposure(Example, new[] { L }, h) / expected, 0.8, 1.25);

    [Fact]
    public void HaMatchesResearchTable() =>
        Assert.InRange(Model.Exposure(Example, new[] { Ha7 }, -1.0) / 1.9, 0.7, 1.4);

    [Fact]
    public void ExposureGrowsAsSunSetsAndScalesWithFRatioSquared()
    {
        double a = Model.Exposure(Example, new[] { L }, -6), b = Model.Exposure(Example, new[] { L }, -8);
        Assert.True(b > a * 3);
        var f10 = Example with { FocalRatio = 10 };
        Assert.Equal(Model.Exposure(Example, new[] { L }, -6) * 100.0 / 36, Model.Exposure(f10, new[] { L }, -6), 6);
    }

    [Fact]
    public void SeaLevelPressureIsBrighter() =>
        Assert.True(Model.Exposure(Example with { PressureHpa = 1013 }, new[] { L }, -6) < Model.Exposure(Example, new[] { L }, -6));

    [Fact]
    public void WindowBoundsGiveRequestedExposures()
    {
        var w = Model.FindWindow(Example, new[] { L }, 3, 30);
        Assert.Equal(WindowKind.Ok, w.Kind);
        Assert.InRange(Model.Exposure(Example, new[] { L }, w.Open!.Value), 2.97, 3.03);
        Assert.InRange(Model.Exposure(Example, new[] { L }, w.Close!.Value), 29.7, 30.3);
        Assert.True(w.Open > w.Close);
        Assert.False(w.LowConfidence);
    }

    [Fact]
    public void WindowAboveMinus5IsFlaggedLowConfidence() =>
        Assert.True(Model.FindWindow(Example, new[] { L }, 1, 10).LowConfidence);

    [Fact]
    public void DimNarrowbandOnSlowOpticsIsReportedNotInvented()
    {
        var edge = new Rig(10, 3.76, 0.75, 100, 0.5, 0, 1013);
        var w = Model.FindWindow(edge, new[] { new Passband(656.3, 3.5, 0.9) }, 1, 10);
        // Whatever the verdict, it must be internally consistent.
        if (w.Kind == WindowKind.TooDim) Assert.True(Model.Exposure(edge, new[] { new Passband(656.3, 3.5, 0.9) }, 0) > 10);
        else Assert.True(w.LowConfidence || w.Open > w.Close);
    }

    [Fact]
    public void DualBandAddsLight()
    {
        double one = Model.ElectronRate(Example, new[] { Ha7 }, -4);
        double two = Model.ElectronRate(Example, new[] { Ha7, new Passband(500.7, 7, 0.9) }, -4);
        Assert.True(two > one * 1.5);
    }

    [Fact]
    public void ParsesAndRejectsPassbands()
    {
        var p = Passband.ParseList("656.3/3.5, 500.7/4/0.8");
        Assert.Equal(2, p.Count);
        Assert.Equal(0.8, p[1].Peak);
        Assert.Throws<FormatException>(() => Passband.ParseList("abc"));
        Assert.Throws<FormatException>(() => Passband.ParseList("656/0"));
        Assert.Throws<FormatException>(() => Passband.ParseList("656/3/1.5"));
        Assert.Throws<FormatException>(() => Passband.ParseList(""));
        Assert.Throws<FormatException>(() => Passband.ParseList("NaN/4"));
        Assert.Throws<FormatException>(() => Passband.ParseList("656/4/NaN"));
        Assert.Throws<FormatException>(() => Passband.ParseList("656/Infinity"));
    }

    [Fact]
    public void BrightEverywhereIsReportedAsTooBright() =>
        Assert.Equal(WindowKind.TooBright, Model.FindWindow(Example, new[] { L }, 1e7, 2e7).Kind);

    [Fact]
    public void PlannerHandlesBlankPassbandsAndTooBright()
    {
        var rows = Planner.Plan(Example, 1e7, 2e7, new[] { new FilterDef("L", "552.5/265/0.95") }, 35.8, -78.6,
            new DateTime(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc);
        Assert.Contains("too bright", rows[0].Window);
    }

    [Fact]
    public void SunElevationMatchesKnownMoments()
    {
        // Equinox noon-ish on the equator at lon 0 is near the zenith.
        Assert.InRange(Sun.Elevation(new DateTime(2026, 3, 20, 12, 7, 0, DateTimeKind.Utc), 0, 0), 89.5, 90);
        // London sunrise, 2026-06-21 about 03:43 UTC: geometric centre ~ -0.8 deg.
        Assert.InRange(Sun.Elevation(new DateTime(2026, 6, 21, 3, 43, 0, DateTimeKind.Utc), 51.48, 0), -1.3, -0.3);
    }

    [Fact]
    public void CrossingFindsDuskAndDawnWithRightDirection()
    {
        var start = new DateTime(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc);
        var dusk = Sun.NextCrossing(start, TimeSpan.FromHours(30), 35.8, -78.6, -6, true)!.Value;
        var dawn = Sun.NextCrossing(start, TimeSpan.FromHours(30), 35.8, -78.6, -6, false)!.Value;
        Assert.InRange(Sun.Elevation(dusk, 35.8, -78.6), -6.01, -5.99);
        Assert.InRange(Sun.Elevation(dawn, 35.8, -78.6), -6.01, -5.99);
        Assert.True(dusk < dawn);
        Assert.Null(Sun.NextCrossing(start, TimeSpan.FromHours(30), 80, 0, -6, true)); // midnight sun
    }

    [Fact]
    public void PlannerFormatsRowsAndBadInput()
    {
        var rows = Planner.Plan(Example, 1, 10, new[] { new FilterDef("L", "552.5/265/0.95"), new FilterDef("X", "nope") },
            35.8, -78.6, new DateTime(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc), TimeZoneInfo.Utc);
        Assert.Equal("Sun up", rows[0].Now);
        Assert.Matches(@"^(\w{3} )?\d\d:\d\d-(\w{3} )?\d\d:\d\d$", rows[0].Dusk);
        Assert.Contains("Bad passband", rows[1].Now);
    }

    [Fact]
    public void SunZeroCrossingMatchesAnalyticSunsetForRaleigh()
    {
        // Independent hand calculation: transit 17:03.9 UTC (EoT +10.7 min), dec -21.9 deg, lat 35.78 -> centre at 0 deg 4h52.4m later = 21:56.3 UTC.
        var t = Sun.NextCrossing(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc), TimeSpan.FromHours(12), 35.78, -78.64, 0, true)!.Value;
        Assert.InRange((t - new DateTime(2026, 12, 2, 21, 56, 20, DateTimeKind.Utc)).TotalMinutes, -2, 2);
    }
}