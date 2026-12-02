namespace SkyFlat.Core;

/// <summary>One filter's turn in a flat run. All thresholds are Sun elevations (deg); clock time never appears.</summary>
/// <param name="StartElevation">Wait until the Sun reaches this (descending at dusk: at or below; rising at dawn: at or above).</param>
/// <param name="EndElevation">The window is over once the Sun passes this.</param>
public record FlatStep(FilterDef Filter, double StartElevation, double EndElevation, double FirstExposure, bool LowConfidence);

public enum StepState { Wait, Go, Missed }

public static class Scheduler
{
    /// <summary>True for a dusk run (Sun going down to the next window), false for dawn. Below the model range the next window is always dawn; above the horizon always dusk.</summary>
    public static bool IsDusk(DateTime utc, double lat, double lon)
    {
        double e = Sun.Elevation(utc, lat, lon);
        return e < Model.MinH ? false : e > Model.MaxH ? true : !IsRising(utc, lat, lon);
    }

    public static bool IsRising(DateTime utc, double lat, double lon) =>
        Sun.Elevation(utc.AddMinutes(1), lat, lon) > Sun.Elevation(utc, lat, lon);

    /// <summary>
    /// Orders the chosen filters by when their windows open. At dusk (Sun descending) the brightest-sky filters go first, i.e. highest
    /// opening elevation: narrowband, then R, G, B, L. At dawn the order flips. Filters with no usable window are returned in <c>Skipped</c> with the reason.
    /// </summary>
    public static (List<FlatStep> Steps, List<string> Skipped) Order(Rig rig, double tMin, double tMax, IEnumerable<FilterDef> chosen, bool descending)
    {
        var steps = new List<FlatStep>();
        var skipped = new List<string>();
        foreach (var f in chosen)
        {
            List<Passband> bands;
            try { bands = Filters.Bands(f); }
            catch (FormatException e) { skipped.Add(e.Message); continue; }
            Window w;
            try { w = Filters.WindowFor(rig, f, bands, tMin, tMax); }
            catch (FormatException e) { skipped.Add(e.Message); continue; }
            if (w.Kind == WindowKind.TooDim) { skipped.Add($"'{f.Name}' too dim for max exposure {tMax:0.#} s even at the horizon"); continue; }
            if (w.Kind == WindowKind.TooBright) { skipped.Add($"'{f.Name}' too bright for min exposure {tMin:0.#} s"); continue; }
            double open = w.Open ?? Model.MaxH, close = w.Close ?? Model.MinH;
            double start = descending ? open : close, end = descending ? close : open;
            steps.Add(new FlatStep(f, start, end, Math.Clamp(Model.Exposure(rig, bands, start), tMin, tMax), w.LowConfidence));
        }
        var ordered = (descending ? steps.OrderByDescending(s => s.StartElevation).ThenByDescending(s => s.EndElevation)
                                  : steps.OrderBy(s => s.StartElevation).ThenBy(s => s.EndElevation)).ToList();
        return (ordered, skipped);
    }

    /// <summary>Wait while the Sun has not yet reached the start; Missed once it is past the end of the window.</summary>
    public static StepState Decide(FlatStep s, bool descending, double sunElevation)
    {
        if (descending) return sunElevation > s.StartElevation ? StepState.Wait : sunElevation < s.EndElevation ? StepState.Missed : StepState.Go;
        return sunElevation < s.StartElevation ? StepState.Wait : sunElevation > s.EndElevation ? StepState.Missed : StepState.Go;
    }
}

public static class Pointing
{
    /// <summary>
    /// Anti-solar azimuth at the wanted altitude, raised above the local horizon plus a margin. Null when no altitude up to 89 deg clears the horizon.
    /// The sky model is for the zenith; pointing off-zenith changes the real brightness (not modelled, closed-loop exposure absorbs it).
    /// </summary>
    public static (double Alt, double Az)? Find(double sunAz, double wantedAlt, Func<double, double>? horizonAlt, double marginDeg = 5)
    {
        double az = ((sunAz + 180) % 360 + 360) % 360;
        double floor = (horizonAlt?.Invoke(az) ?? 0) + marginDeg;
        double alt = Math.Max(wantedAlt, floor);
        return alt > 89 ? null : (alt, az);
    }
}
