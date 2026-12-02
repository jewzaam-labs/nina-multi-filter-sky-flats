using System.Globalization;

namespace SkyFlat.Core;

public record FilterDef(string Name, string Passbands);

/// <summary>One display row: everything is already formatted for the panel and the log.</summary>
public record PlanRow(string Name, string Now, string Window, string Dusk, string Dawn);

public static class Planner
{
    /// <summary>Predicts for every filter the current exposure, the Sun-elevation window and today's dusk/dawn clock times (local).</summary>
    public static List<PlanRow> Plan(Rig rig, double tMin, double tMax, IEnumerable<FilterDef> filters,
                                     double lat, double lon, DateTime nowUtc, TimeZoneInfo tz)
    {
        nowUtc = DateTime.SpecifyKind(nowUtc.ToUniversalTime(), DateTimeKind.Utc);
        double sun = Sun.Elevation(nowUtc, lat, lon);
        var rows = new List<PlanRow>();
        foreach (var f in filters)
        {
            List<Passband> bands;
            try { bands = Passband.ParseList(f.Passbands); }
            catch (FormatException e) { rows.Add(new PlanRow(f.Name, e.Message, "", "", "")); continue; }

            string now = sun > Model.MaxH ? "Sun up"
                : sun < Model.MinH ? "night"
                : Fmt(Model.Exposure(rig, bands, sun)) + (sun > Model.GoodH ? " ?" : "");
            var w = Model.FindWindow(rig, bands, tMin, tMax);
            if (w.Kind == WindowKind.TooDim)
            {
                rows.Add(new PlanRow(f.Name, now, "too dim: raise max exposure", "", ""));
                continue;
            }
            if (w.Kind == WindowKind.TooBright)
            {
                rows.Add(new PlanRow(f.Name, now, "too bright: lower min exposure", "", ""));
                continue;
            }
            string win = $"{El(w.Open, "above 0")} to {El(w.Close, "below -15")}" + (w.LowConfidence ? " (low confidence)" : "");
            // Window ends are model limits when null: use them as the clock bounds too.
            double hOpen = w.Open ?? Model.MaxH, hClose = w.Close ?? Model.MinH;
            string dusk = Span(nowUtc, lat, lon, hOpen, hClose, true, tz);
            string dawn = Span(nowUtc, lat, lon, hClose, hOpen, false, tz);
            rows.Add(new PlanRow(f.Name, now, win, dusk, dawn));
        }
        return rows;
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
