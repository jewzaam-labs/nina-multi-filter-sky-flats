using System.Globalization;

namespace SkyFlat.Core;

/// <summary>One display row: everything is already formatted for the panel and the log.</summary>
public record PlanRow(string Name, string Now, string Window, string Dusk, string Dawn);

public static class Planner
{
    /// <summary>Predicts for every filter the current exposure, the Sun-elevation window and the next dusk/dawn clock times (local; the elevation is the real quantity).</summary>
    public static List<PlanRow> Plan(Rig rig, double tMin, double tMax, IEnumerable<FilterDef> filters,
                                     double lat, double lon, DateTime nowUtc, TimeZoneInfo tz)
    {
        nowUtc = DateTime.SpecifyKind(nowUtc.ToUniversalTime(), DateTimeKind.Utc);
        double sun = Sun.Elevation(nowUtc, lat, lon);
        var rows = new List<PlanRow>();
        foreach (var f in filters)
        {
            List<Passband> bands;
            try { bands = Filters.Bands(f); }
            catch (FormatException e) { rows.Add(new PlanRow(f.Name, e.Message, "", "", "")); continue; }

            Window w;
            try { w = Filters.WindowFor(rig, f, bands, tMin, tMax); }
            catch (FormatException e) { rows.Add(new PlanRow(f.Name, e.Message, "", "", "")); continue; }
            if (w.Kind != WindowKind.Ok)
            {
                rows.Add(new PlanRow(f.Name, "-", w.Kind == WindowKind.TooDim ? "too dim: raise max exposure" : "too bright: lower min exposure", "", ""));
                continue;
            }
            string now = NowText(rig, bands, w, sun, Scheduler.IsDusk(nowUtc, lat, lon));
            string win = $"{El(w.Open, "above 0")} to {El(w.Close, "below -15")}" + (w.LowConfidence ? " (low confidence)" : "") + (w.Manual ? " (manual)" : "");
            // Window ends are model limits when null: use them as the clock bounds too.
            double hOpen = w.Open ?? Model.MaxH, hClose = w.Close ?? Model.MinH;
            rows.Add(new PlanRow(f.Name, now, win, Span(nowUtc, lat, lon, hOpen, hClose, true, tz), Span(nowUtc, lat, lon, hClose, hOpen, false, tz)));
        }
        return rows;
    }

    /// <summary>The exposure only while the filter's window is open; otherwise when it opens or that it is over (an exposure for a closed window is meaningless).</summary>
    static string NowText(Rig rig, List<Passband> bands, Window w, double sun, bool dusk)
    {
        double open = w.Open ?? Model.MaxH, close = w.Close ?? Model.MinH;
        double start = dusk ? open : close;
        if (dusk ? sun > open : sun < close) return "opens at " + start.ToString("0.0", CultureInfo.InvariantCulture) + "°";
        if (dusk ? sun < close : sun > open) return "closed";
        return Fmt(Model.Exposure(rig, bands, sun)) + (sun > Model.GoodH ? " ?" : "");
    }

    static string Span(DateTime nowUtc, double lat, double lon, double first, double second, bool descending, TimeZoneInfo tz)
    {
        var horizon = TimeSpan.FromHours(36);
        var a = Sun.NextCrossing(nowUtc, horizon, lat, lon, first, descending);
        var b = Sun.NextCrossing(nowUtc, horizon, lat, lon, second, descending);
        if (b is null)
        {
            double cur = Sun.Elevation(nowUtc, lat, lon);
            bool inside = cur <= Math.Max(first, second) && cur >= Math.Min(first, second);
            return a is not null ? Clock(a.Value, nowUtc, tz) + "-?" : inside ? "now-?" : "none";
        }
        if (a is null || b < a) a = nowUtc; // already inside the window
        return $"{Clock(a.Value, nowUtc, tz)}-{Clock(b.Value, nowUtc, tz)}";
    }

    static string Clock(DateTime utc, DateTime nowUtc, TimeZoneInfo tz)
    {
        var l = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
        bool sameDay = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, tz).Date == l.Date;
        return l.ToString(sameDay ? "HH:mm" : "ddd HH:mm", CultureInfo.InvariantCulture);
    }

    static string El(double? h, string whenNull) => h is null ? whenNull : h.Value.ToString("0.0", CultureInfo.InvariantCulture) + "°";

    public static string Fmt(double seconds) => seconds < 10 ? seconds.ToString("0.00", CultureInfo.InvariantCulture) + " s"
        : seconds.ToString("0", CultureInfo.InvariantCulture) + " s";
}
