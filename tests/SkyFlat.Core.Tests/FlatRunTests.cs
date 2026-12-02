using SkyFlat.Core;

namespace SkyFlat.Core.Tests;

public class FlatRunTests
{
    static readonly Rig Edge = new(10, 3.76, 0.75, 100, 0.5, 0, 1000);
    static FilterDef[] All => new[]
    {
        new FilterDef("L", FilterKind.Luminance), new FilterDef("R", FilterKind.Red), new FilterDef("G", FilterKind.Green),
        new FilterDef("B", FilterKind.Blue), new FilterDef("Ha", FilterKind.Ha, 7), new FilterDef("OIII", FilterKind.OIII, 7),
    };

    [Fact]
    public void DuskOrdersNarrowbandFirstThenRGBThenL()
    {
        var (steps, _) = Scheduler.Order(Edge, 1, 60, All, descending: true);
        var names = steps.Select(s => s.Filter.Name).ToList();
        Assert.True(names.IndexOf("Ha") < names.IndexOf("R"), string.Join(",", names));
        Assert.True(names.IndexOf("R") < names.IndexOf("G"));
        Assert.True(names.IndexOf("G") < names.IndexOf("B"));
        Assert.True(names.IndexOf("B") < names.IndexOf("L"));
        Assert.All(steps, s => Assert.True(s.StartElevation >= s.EndElevation));
    }

    [Fact]
    public void DawnIsTheReverseOfDusk()
    {
        var dusk = Scheduler.Order(Edge, 1, 60, All, true).Steps.Select(s => s.Filter.Name).ToList();
        var (dawnSteps, _) = Scheduler.Order(Edge, 1, 60, All, false);
        Assert.Equal(dusk.AsEnumerable().Reverse(), dawnSteps.Select(s => s.Filter.Name));
        Assert.All(dawnSteps, s => Assert.True(s.StartElevation <= s.EndElevation));
    }

    [Fact]
    public void UnusableFiltersAreSkippedWithAReason()
    {
        var (steps, skipped) = Scheduler.Order(Edge, 1, 60, new[] { new FilterDef("X", FilterKind.Unset), new FilterDef("L", FilterKind.Luminance) }, true);
        Assert.Single(steps);
        Assert.Contains("choose a filter type", skipped.Single());
    }

    [Fact]
    public void DecideWaitsGoesAndMisses()
    {
        var s = new FlatStep(new FilterDef("L", FilterKind.Luminance), -4, -8, 2, false);
        Assert.Equal(StepState.Wait, Scheduler.Decide(s, true, -2));
        Assert.Equal(StepState.Go, Scheduler.Decide(s, true, -6));
        Assert.Equal(StepState.Missed, Scheduler.Decide(s, true, -9));
        var d = new FlatStep(new FilterDef("L", FilterKind.Luminance), -8, -4, 2, false);
        Assert.Equal(StepState.Wait, Scheduler.Decide(d, false, -12));
        Assert.Equal(StepState.Go, Scheduler.Decide(d, false, -6));
        Assert.Equal(StepState.Missed, Scheduler.Decide(d, false, -2));
    }

    [Fact]
    public void RisingAndSettingAreDetected()
    {
        // Raleigh: elevation falling around 21:00 UTC in December, rising around 12:00 UTC.
        Assert.False(Scheduler.IsRising(new DateTime(2026, 12, 2, 21, 0, 0, DateTimeKind.Utc), 35.78, -78.64));
        Assert.True(Scheduler.IsRising(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc), 35.78, -78.64));
    }

    [Fact]
    public void RunDirectionFollowsTheNextWindow()
    {
        double lat = 35.78, lon = -78.64;
        Assert.False(Scheduler.IsDusk(new DateTime(2026, 12, 2, 5, 0, 0, DateTimeKind.Utc), lat, lon));  // night: next is dawn
        Assert.True(Scheduler.IsDusk(new DateTime(2026, 12, 2, 18, 0, 0, DateTimeKind.Utc), lat, lon));  // afternoon: dusk
        Assert.True(Scheduler.IsDusk(new DateTime(2026, 12, 2, 22, 2, 0, DateTimeKind.Utc), lat, lon));  // twilight, Sun falling
        Assert.False(Scheduler.IsDusk(new DateTime(2026, 12, 2, 11, 55, 0, DateTimeKind.Utc), lat, lon)); // twilight, Sun rising
    }

    [Fact]
    public void PointingIsAntiSolarAndAboveTheHorizon()
    {
        var p = Pointing.Find(250, 80, null)!.Value;
        Assert.Equal(70, p.Az);
        Assert.Equal(80, p.Alt);
        var high = Pointing.Find(250, 20, az => az > 60 && az < 80 ? 40 : 0)!.Value; // hill at az 70
        Assert.Equal(45, high.Alt);
        Assert.Null(Pointing.Find(250, 20, _ => 88));
    }

    [Fact]
    public void SunAzimuthIsSouthAtNoonAndWestInTheEvening()
    {
        var noon = Sun.Position(new DateTime(2026, 12, 2, 17, 4, 0, DateTimeKind.Utc), 35.78, -78.64); // local solar noon
        Assert.InRange(noon.Azimuth, 178, 182);
        var eve = Sun.Position(new DateTime(2026, 12, 2, 21, 56, 0, DateTimeKind.Utc), 35.78, -78.64); // sunset
        Assert.InRange(eve.Azimuth, 235, 250);
    }

    [Theory]
    [InlineData("Ha", FilterKind.Ha, null)]
    [InlineData("Ha 3nm", FilterKind.Ha, 3.0)]
    [InlineData("H-alpha 3.5nm", FilterKind.Ha, 3.5)]
    [InlineData("OIII", FilterKind.OIII, null)]
    [InlineData("O3 4nm", FilterKind.OIII, 4.0)]
    [InlineData("S2", FilterKind.SII, null)]
    [InlineData("Green", FilterKind.Green, null)]
    [InlineData("Lum", FilterKind.Luminance, null)]
    [InlineData("Dual", FilterKind.Unset, null)]
    [InlineData("S", FilterKind.Unset, null)]
    [InlineData("HaOIII", FilterKind.HaOIII, null)]
    [InlineData("", FilterKind.Unset, null)]
    public void DetectsFilterTypeFromName(string name, FilterKind kind, double? width)
    {
        var d = Filters.Detect(name);
        Assert.Equal(kind, d.Kind);
        Assert.Equal(width, d.WidthNm);
    }

    [Fact]
    public void DualBandHasTwoLines() => Assert.Equal(2, Filters.Bands(new FilterDef("D", FilterKind.HaOIII, 5)).Count);

    [Fact]
    public void NarrowbandNeedsAWidth() => Assert.Throws<FormatException>(() => Filters.Bands(new FilterDef("Ha", FilterKind.Ha, 0)));

    [Fact]
    public void ManualElevationsReplaceTheModelWindow()
    {
        var rig = new Rig(10, 3.76, 0.75, 100, 0.5, 0, 1000);
        var model = Scheduler.Order(rig, 1, 60, new[] { new FilterDef("L", FilterKind.Luminance) }, true).Steps.Single();
        var manual = Scheduler.Order(rig, 1, 60, new[] { new FilterDef("L", FilterKind.Luminance, 5, -2, -4) }, true).Steps.Single();
        Assert.NotEqual(model.StartElevation, manual.StartElevation);
        Assert.Equal(-2, manual.StartElevation);
        Assert.Equal(-4, manual.EndElevation);
        // one end manual keeps the model's other end
        var half = Scheduler.Order(rig, 1, 60, new[] { new FilterDef("L", FilterKind.Luminance, 5, -2, null) }, true).Steps.Single();
        Assert.Equal(-2, half.StartElevation);
        Assert.Equal(model.EndElevation, half.EndElevation, 6);
    }

    [Fact]
    public void BadManualElevationsAreSkippedWithAReason()
    {
        var rig = new Rig(10, 3.76, 0.75, 100, 0.5, 0, 1000);
        var (steps, skipped) = Scheduler.Order(rig, 1, 60, new[] { new FilterDef("L", FilterKind.Luminance, 5, -6, -3), new FilterDef("R", FilterKind.Red, 5, 40, null) }, true);
        Assert.Empty(steps);
        Assert.Equal(2, skipped.Count);
    }

    [Fact]
    public void ManualWindowRescuesAFilterTheModelCallsTooDim()
    {
        var rig = new Rig(10, 3.76, 0.75, 100, 0.5, 0, 1000);
        Assert.Empty(Scheduler.Order(rig, 1, 2, new[] { new FilterDef("SII", FilterKind.SII, 3) }, true).Steps);
        var (steps, _) = Scheduler.Order(rig, 1, 2, new[] { new FilterDef("SII", FilterKind.SII, 3, 0, -1) }, true);
        Assert.Single(steps);
    }
}