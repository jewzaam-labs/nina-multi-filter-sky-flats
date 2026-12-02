using System.Globalization;

namespace SkyFlat.Core;

/// <summary>One filter passband modelled as a box: centre and full width in nm, peak transmission 0..1.</summary>
public record Passband(double CenterNm, double WidthNm, double Peak = 0.9)
{
    /// <summary>Parses "656.3/3.5" or "656.3/3.5/0.9", several separated by ',' or ';' (dual-band filters).</summary>
    public static List<Passband> ParseList(string text)
    {
        var list = new List<Passband>();
        foreach (var part in text.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var f = part.Split('/', StringSplitOptions.TrimEntries);
            if (f.Length is < 2 or > 3
                || !double.TryParse(f[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var c)
                || !double.TryParse(f[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var w)
                || !(w > 0 && c - w / 2 >= 300 && c + w / 2 <= 1000))
                throw new FormatException($"Bad passband '{part}': use centre/width[/peak], e.g. 656.3/3.5");
            double peak = 0.9;
            if (f.Length == 3 && (!double.TryParse(f[2], NumberStyles.Float, CultureInfo.InvariantCulture, out peak) || !(peak > 0 && peak <= 1)))
                throw new FormatException($"Bad peak transmission in '{part}': use 0..1");
            list.Add(new Passband(c, w, peak));
        }
        if (list.Count == 0) throw new FormatException("No passband given");
        return list;
    }
}

/// <summary>Telescope + camera + exposure target. FocalRatio and PixelUm describe the optical train; Throughput is mirrors/lenses/obstruction lumped.</summary>
public record Rig(double FocalRatio, double PixelUm = 3.76, double Throughput = 0.75, double Gain = 100,
                  double FillFraction = 0.5, double SkyOffsetMag = 0, double PressureHpa = 1013.25);

/// <summary>Twilight zenith sky brightness (Patat et al. 2006, A&amp;A 455, 385) and the camera side of the photon budget.</summary>
public static class Model
{
    // Patat 2006 Table 1 (UBVRI zenith): a0, a1, a2, gamma; Vega-to-AB offsets and effective wavelengths (Blanton & Roweis 2007).
    static readonly double[] LamEff = { 357.1, 434.4, 545.6, 644.2, 799.4 };
    static readonly double[] A0 = { 11.78, 11.84, 11.84, 11.40, 10.93 };
    static readonly double[] A1 = { 1.376, 1.411, 1.518, 1.567, 1.470 };
    static readonly double[] A2 = { -0.039, -0.041, -0.057, -0.064, -0.062 };
    static readonly double[] Gam = { 1.23, 1.24, 1.14, 1.09, 0.94 };
    static readonly double[] AbOff = { 0.79, -0.09, 0.02, 0.21, 0.45 };

    // ASI2600MM QE, Univ. of Arizona ITL report (docs/research.md): 350..1000 nm.
    static readonly double[] QeNm = { 350, 400, 420, 450, 500, 550, 600, 650, 700, 750, 800, 850, 900, 950, 1000 };
    static readonly double[] QeVal = { .142, .723, .844, .897, .910, .818, .702, .557, .417, .307, .223, .136, .095, .044, .019 };

    public const double MinH = -15, MaxH = 0, GoodH = -5;
    const double ParanalHpa = 743, AbPhotons = 3.631e-23 / 6.62607015e-34, ArcsecPerRad = 206264.806;

    public static double Qe(double nm)
    {
        if (nm <= QeNm[0]) return QeVal[0];
        if (nm >= QeNm[^1]) return QeVal[^1];
        return Interp(QeNm, QeVal, nm);
    }

    /// <summary>Camera e-/ADU at a ZWO gain setting (0.1 dB steps, anchored at the ITL value for gain 20).</summary>
    public static double ElectronsPerAdu(double gain) => 0.60 * Math.Pow(10, -(gain - 20) / 200);

    /// <summary>Zenith sky surface brightness in AB mag/arcsec^2 at wavelength nm for Sun elevation h (deg). Above -5 deg (z under 95) the fit is extrapolated linearly with Patat's slope gamma.</summary>
    public static double SkyAb(double nm, double hDeg, double pressureHpa)
    {
        double z = 90 - Math.Clamp(hDeg, MinH, MaxH), d = z - 95;
        var mu = new double[5];
        for (int i = 0; i < 5; i++)
        {
            double vega = z >= 95 ? A0[i] + A1[i] * d + A2[i] * d * d : A0[i] + Gam[i] * d;
            mu[i] = vega + AbOff[i];
        }
        return Interp(LamEff, mu, nm) - 2.5 * Math.Log10(pressureHpa / ParanalHpa);
    }

    /// <summary>Electrons per pixel per second from the twilight sky through the given passbands.</summary>
    public static double ElectronRate(Rig rig, IEnumerable<Passband> bands, double hDeg)
    {
        double p = rig.PixelUm * 1e-6;
        double etendue = ArcsecPerRad * ArcsecPerRad * p * p * Math.PI / 4 / (rig.FocalRatio * rig.FocalRatio);
        double sum = 0;
        foreach (var b in bands)
        {
            int n = Math.Max(8, (int)Math.Ceiling(b.WidthNm));
            double dl = b.WidthNm / n, lo = b.CenterNm - b.WidthNm / 2;
            for (int k = 0; k < n; k++)
            {
                double lam = lo + (k + 0.5) * dl;
                sum += b.Peak * Math.Pow(10, -0.4 * SkyAb(lam, hDeg, rig.PressureHpa)) * Qe(lam) * dl / lam;
            }
        }
        return AbPhotons * etendue * rig.Throughput * sum * Math.Pow(10, -0.4 * rig.SkyOffsetMag);
    }

    /// <summary>Exposure (s) that puts the mean sky at FillFraction of 16-bit full scale.</summary>
    public static double Exposure(Rig rig, IEnumerable<Passband> bands, double hDeg) =>
        rig.FillFraction * 65535 * ElectronsPerAdu(rig.Gain) / ElectronRate(rig, bands, hDeg);

    /// <summary>
    /// Sun elevations bounding the usable window: exposure shortens as the Sun rises, so Open (higher Sun) is where exposure
    /// reaches <c>tMin</c> and Close (lower Sun) where it reaches <c>tMax</c>. A null bound means the limit lies outside the model range.
    /// </summary>
    public static Window FindWindow(Rig rig, IReadOnlyList<Passband> bands, double tMin, double tMax)
    {
        double tTop = Exposure(rig, bands, MaxH), tBot = Exposure(rig, bands, MinH);
        if (tTop > tMax) return new Window(null, null, WindowKind.TooDim);
        if (tBot < tMin) return new Window(null, null, WindowKind.TooBright);
        double? open = tTop > tMin ? null : Solve(rig, bands, tMin);
        double? close = tBot < tMax ? null : Solve(rig, bands, tMax);
        return new Window(open, close, WindowKind.Ok);
    }

    static double Solve(Rig rig, IReadOnlyList<Passband> bands, double t)
    {
        double lo = MinH, hi = MaxH;
        for (int i = 0; i < 40; i++)
        {
            double m = (lo + hi) / 2;
            if (Exposure(rig, bands, m) > t) lo = m; else hi = m;
        }
        return (lo + hi) / 2;
    }

    static double Interp(double[] xs, double[] ys, double x)
    {
        if (x <= xs[0]) return ys[0];
        if (x >= xs[^1]) return ys[^1];
        int i = Array.FindLastIndex(xs, v => v <= x);
        return ys[i] + (ys[i + 1] - ys[i]) * (x - xs[i]) / (xs[i + 1] - xs[i]);
    }
}

public enum WindowKind { Ok, TooDim, TooBright }

/// <param name="Open">Sun elevation where the window opens at dusk (higher Sun); null = above 0 deg, outside the model.</param>
/// <param name="Close">Sun elevation where it closes (lower Sun); null = below -15 deg, outside the model.</param>
public record Window(double? Open, double? Close, WindowKind Kind)
{
    /// <summary>Low confidence when a bound lies where the sky fit is extrapolated (above -5 deg) or outside the model.</summary>
    public bool LowConfidence => Kind == WindowKind.Ok && (Open is null || Open > Model.GoodH || Close is null || Close > Model.GoodH);
}
