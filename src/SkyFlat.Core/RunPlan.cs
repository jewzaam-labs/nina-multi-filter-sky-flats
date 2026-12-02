using System.Globalization;
using System.Text;

namespace SkyFlat.Core;

/// <summary>Overheads that eat into a filter's window. All explicit settings; the "measure filter change" instruction can fill FilterChangeSeconds from the real wheel.</summary>
public record PlanTiming(double FilterChangeSeconds = 10, double FocusSeconds = 5, double DownloadSeconds = 1, int TrialFrames = 2,
                         IReadOnlyDictionary<string, double>? Transitions = null)
{
    public static string Key(string from, string to) => from + ">" + to;

    /// <summary>Measured seconds for changing from one specific filter to another (focus offsets differ per pair), else the general filter change time.</summary>
    public double ChangeFor(string? from, string to) =>
        from is not null && Transitions is not null && Transitions.TryGetValue(Key(from, to), out var s) ? s : FilterChangeSeconds;
}

/// <param name="Start">When this filter's first frame begins (after any wait and the filter change).</param>
public record PlanLine(FlatStep Step, int Index, DateTime Start, DateTime End, int Planned, int Fits, double FirstExposure, double LastExposure, double WaitedSeconds, string Note);

public static class RunPlan
{
    /// <summary>
    /// Walks the run in time: wait for each window, change filter (+ focus), spend trial frames while the closed loop finds the exposure,
    /// then take flats at the exposure the model predicts for the Sun elevation at that moment. Stops a filter when the window closes.
    /// </summary>
    public static List<PlanLine> Simulate(Rig rig, double tMin, double tMax, IReadOnlyList<FlatStep> steps, bool descending,
                                          int flatsPerFilter, PlanTiming timing, double lat, double lon, DateTime nowUtc)
    {
        var lines = new List<PlanLine>();
        var t = DateTime.SpecifyKind(nowUtc.ToUniversalTime(), DateTimeKind.Utc);
        int index = 0;
        string? previous = null; // the filter the wheel is on after the last one that ran
        foreach (var step in steps)
        {
            index++;
            double waited = 0;
            var state = Scheduler.Decide(step, descending, Sun.Elevation(t, lat, lon));
            if (state == StepState.Wait)
            {
                var at = Sun.NextCrossing(t, TimeSpan.FromHours(36), lat, lon, step.StartElevation, descending);
                if (at is null) { lines.Add(new PlanLine(step, index, t, t, flatsPerFilter, 0, 0, 0, 0, "Sun never reaches this window")); continue; }
                waited = (at.Value - t).TotalSeconds;
                t = at.Value;
            }
            else if (state == StepState.Missed) { lines.Add(new PlanLine(step, index, t, t, flatsPerFilter, 0, 0, 0, 0, "window already passed")); continue; }

            t = t.AddSeconds(timing.ChangeFor(previous, step.Filter.Name) + timing.FocusSeconds);
            var bands = Filters.Bands(step.Filter);
            var begin = t;
            double first = 0, last = 0;
            int trial = 0, taken = 0;
            string note = "";
            while (taken < flatsPerFilter)
            {
                double h = Sun.Elevation(t, lat, lon);
                if (Scheduler.Decide(step, descending, h) == StepState.Missed) { note = "window closed"; break; }
                double e = Math.Clamp(Model.Exposure(rig, bands, h), tMin, tMax);
                if (trial < timing.TrialFrames) trial++;
                else { if (taken == 0) first = e; last = e; taken++; }
                t = t.AddSeconds(e + timing.DownloadSeconds);
            }
            if (taken == 0 && note == "") note = "no time left";
            if (taken > 0) previous = step.Filter.Name;
            lines.Add(new PlanLine(step, index, begin, t, flatsPerFilter, taken, first, last, waited, note));
        }
        return lines;
    }

    /// <summary>The panel's run description: order, Sun elevation span, clock span, how many subs fit, exposure range.</summary>
    public static string Describe(IReadOnlyList<PlanLine> lines, IEnumerable<string> skipped, bool descending, double sunNow, int flatsPerFilter, PlanTiming timing, TimeZoneInfo tz, DateTime nowUtc)
    {
        var sb = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;
        sb.AppendLine($"{(descending ? "Dusk" : "Dawn")} run, Sun now {sunNow.ToString("0.0", inv)}°, up to {flatsPerFilter} flats per filter " +
                      $"(filter change {timing.FilterChangeSeconds:0.#} s{(timing.Transitions is { Count: > 0 } ? $", {timing.Transitions.Count} measured transitions" : "")} + focus {timing.FocusSeconds:0.#} s, download {timing.DownloadSeconds:0.#} s, {timing.TrialFrames} trial frames):");
        foreach (var l in lines)
        {
            string el = $"Sun {l.Step.StartElevation.ToString("0.0", inv)}° to {l.Step.EndElevation.ToString("0.0", inv)}°";
            string when = l.Fits == 0 && l.Note != "" && l.Start == l.End ? l.Note
                : $"{Clock(l.Start, nowUtc, tz)}-{Clock(l.End, nowUtc, tz)}, {l.Fits} of {l.Planned} flats, {l.FirstExposure.ToString("0.0", inv)}-{l.LastExposure.ToString("0.0", inv)} s"
                  + (l.Note != "" ? $" ({l.Note})" : "") + (l.Step.LowConfidence ? " ?" : "");
            sb.AppendLine($" {l.Index}. {l.Step.Filter.Name,-8} {el,-24} {when}");
        }
        foreach (var s in skipped) sb.AppendLine("    skipped: " + s);
        var done = lines.Where(l => l.Fits > 0).ToList();
        if (done.Count > 0)
            sb.AppendLine($"Total {(done[^1].End - done[0].Start).TotalMinutes:0} min from the first flat, {done.Sum(l => l.Fits)} flats. '?' = extrapolated sky model.");
        return sb.ToString();
    }

    static string Clock(DateTime utc, DateTime nowUtc, TimeZoneInfo tz)
    {
        var l = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        bool sameDay = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz).Date == l.Date;
        return l.ToString(sameDay ? "HH:mm:ss" : "ddd HH:mm:ss", CultureInfo.InvariantCulture);
    }
}
