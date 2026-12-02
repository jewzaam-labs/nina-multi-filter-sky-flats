using System.Globalization;
using System.Text.RegularExpressions;

namespace SkyFlat.Core;

public enum FilterKind { Unset, Luminance, Red, Green, Blue, Ha, OIII, SII, HaOIII, SIIOIII }

/// <summary>What the user picks for a filter: a type from a list, plus a width in nm for narrowband. No passband text, no lookup.</summary>
/// <param name="OpenElevation">Optional manual Sun elevation where the window opens (the higher Sun); blank = from the sky model.</param>
/// <param name="CloseElevation">Optional manual Sun elevation where the window closes (the lower Sun); blank = from the sky model.</param>
public record FilterDef(string Name, FilterKind Kind, double WidthNm = 5, double? OpenElevation = null, double? CloseElevation = null);

public static class Filters
{
    public static readonly double[] WidthChoices = { 3, 3.5, 4, 5, 6, 6.5, 7, 8, 10, 12 };

    const double Ha = 656.3, OIII = 500.7, SII = 671.6;

    /// <summary>The filter's window: the sky model, with the user's manual Sun elevations replacing either end. Both ends manual also rescues a filter the model calls too dim/bright.</summary>
    public static Window WindowFor(Rig rig, FilterDef f, IReadOnlyList<Passband> bands, double tMin, double tMax)
    {
        var w = Model.FindWindow(rig, bands, tMin, tMax);
        if (f.OpenElevation is null && f.CloseElevation is null) return w;
        double? open = f.OpenElevation ?? w.Open, close = f.CloseElevation ?? w.Close;
        if (w.Kind != WindowKind.Ok && !(f.OpenElevation is not null && f.CloseElevation is not null)) return w;
        foreach (var v in new[] { f.OpenElevation, f.CloseElevation })
            if (v is { } x && !(x >= -20 && x <= 10)) throw new FormatException($"'{f.Name}': manual Sun elevation must be between -20 and 10");
        if (open is { } o && close is { } c && !(o > c)) throw new FormatException($"'{f.Name}': the window must open at a higher Sun than it closes");
        return new Window(open, close, WindowKind.Ok, Manual: true, LowConfidenceKnown: f.OpenElevation is not null && f.CloseElevation is not null);
    }

    public static bool IsNarrowband(FilterKind k) => k >= FilterKind.Ha;

    public static string Label(FilterKind k) => k switch
    {
        FilterKind.Luminance => "Luminance / UV-IR cut", FilterKind.Red => "Red", FilterKind.Green => "Green", FilterKind.Blue => "Blue",
        FilterKind.Ha => "H-alpha", FilterKind.OIII => "OIII", FilterKind.SII => "SII",
        FilterKind.HaOIII => "H-alpha + OIII (dual)", FilterKind.SIIOIII => "SII + OIII (dual)", _ => "(choose type)"
    };

    /// <summary>Box passbands for a filter. LRGB use the Baader CMOS-optimised edges (docs/research.md); narrowband use the emission-line centres.</summary>
    public static List<Passband> Bands(FilterDef f)
    {
        double w = f.WidthNm;
        if (IsNarrowband(f.Kind) && !(w > 0 && w <= 100)) throw new FormatException($"'{f.Name}': choose a width");
        return f.Kind switch
        {
            FilterKind.Luminance => new() { new(552.5, 265, 0.95) },
            FilterKind.Red => new() { new(642.5, 95, 0.95) },
            FilterKind.Green => new() { new(535, 90, 0.95) },
            FilterKind.Blue => new() { new(455, 110, 0.95) },
            FilterKind.Ha => new() { new(Ha, w) },
            FilterKind.OIII => new() { new(OIII, w) },
            FilterKind.SII => new() { new(SII, w) },
            FilterKind.HaOIII => new() { new(Ha, w), new(OIII, w) },
            FilterKind.SIIOIII => new() { new(SII, w), new(OIII, w) },
            _ => throw new FormatException($"'{f.Name}': choose a filter type")
        };
    }

    /// <summary>Guesses type (and width, if the name carries "3nm") from a NINA filter name. Unknown names stay Unset so the user chooses; nothing is guessed silently.</summary>
    public static (FilterKind Kind, double? WidthNm) Detect(string name)
    {
        string lower = (name ?? "").ToLowerInvariant().Replace('α', 'a');
        var m = Regex.Match(lower, @"^(?<n>.*?)\s*(?<w>\d+(\.\d+)?)\s*nm\s*$");
        string core = Regex.Replace(m.Success ? m.Groups["n"].Value : lower, "[^a-z0-9]", "");
        double? width = m.Success && m.Groups["w"].Success && double.TryParse(m.Groups["w"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
        var kind = core switch
        {
            "l" or "lum" or "luminance" or "clear" or "uvir" or "uvircut" => FilterKind.Luminance,
            "r" or "red" => FilterKind.Red,
            "g" or "green" => FilterKind.Green,
            "b" or "blue" => FilterKind.Blue,
            "ha" or "halpha" => FilterKind.Ha,
            "oiii" or "o3" => FilterKind.OIII,
            "sii" or "s2" => FilterKind.SII,
            "haoiii" or "hao3" or "halphaoiii" or "ho" => FilterKind.HaOIII,
            "siioiii" or "s2o3" or "so" => FilterKind.SIIOIII,
            _ => FilterKind.Unset
        };
        return (kind, IsNarrowband(kind) ? width : null);
    }
}
