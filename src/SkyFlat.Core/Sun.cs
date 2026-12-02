namespace SkyFlat.Core;

public static class Sun
{
    /// <summary>Geometric elevation (deg, no refraction) of the Sun's centre. Low-precision Almanac series, good to about 0.01 deg.</summary>
    public static double Elevation(DateTime utc, double latDeg, double lonDeg) => Position(utc, latDeg, lonDeg).Elevation;

    /// <summary>Geometric elevation and azimuth (deg, north 0, east 90) of the Sun's centre.</summary>
    public static (double Elevation, double Azimuth) Position(DateTime utc, double latDeg, double lonDeg)
    {
        double n = utc.ToUniversalTime().Subtract(new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc)).TotalDays;
        double L = 280.460 + 0.9856474 * n, g = Rad(357.528 + 0.9856003 * n);
        double lam = Rad(L + 1.915 * Math.Sin(g) + 0.020 * Math.Sin(2 * g));
        double eps = Rad(23.439 - 0.0000004 * n);
        double ra = Math.Atan2(Math.Cos(eps) * Math.Sin(lam), Math.Cos(lam));
        double dec = Math.Asin(Math.Sin(eps) * Math.Sin(lam));
        double gmst = 280.46061837 + 360.98564736629 * n;
        double ha = Rad(gmst + lonDeg) - ra, lat = Rad(latDeg);
        double sinAlt = Math.Sin(dec) * Math.Sin(lat) + Math.Cos(dec) * Math.Cos(lat) * Math.Cos(ha);
        double az = Math.Atan2(-Math.Sin(ha) * Math.Cos(dec), Math.Sin(dec) * Math.Cos(lat) - Math.Cos(dec) * Math.Sin(lat) * Math.Cos(ha));
        return (Deg(Math.Asin(Math.Clamp(sinAlt, -1, 1))), (Deg(az) % 360 + 360) % 360);
    }

    /// <summary>Next time (UTC) within <paramref name="span"/> after <paramref name="from"/> that the Sun crosses <paramref name="elev"/> in the given direction; null if none.</summary>
    public static DateTime? NextCrossing(DateTime from, TimeSpan span, double lat, double lon, double elev, bool descending)
    {
        var step = TimeSpan.FromMinutes(2);
        var t0 = from.ToUniversalTime();
        double e0 = Elevation(t0, lat, lon) - elev;
        for (var t = t0 + step; t <= t0 + span; t += step)
        {
            double e1 = Elevation(t, lat, lon) - elev;
            if (descending ? e0 > 0 && e1 <= 0 : e0 < 0 && e1 >= 0)
            {
                DateTime a = t - step, b = t;
                for (int i = 0; i < 20; i++)
                {
                    var m = a + (b - a) / 2;
                    bool above = Elevation(m, lat, lon) - elev > 0;
                    if (above == descending) a = m; else b = m;
                }
                return b;
            }
            e0 = e1;
        }
        return null;
    }

    static double Rad(double d) => d * Math.PI / 180;
    static double Deg(double r) => r * 180 / Math.PI;
}
