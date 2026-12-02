using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Windows.Input;
using NINA.Core.Utility;
using NINA.Profile.Interfaces;
using SkyFlat.Core;

namespace SkyFlat.Plugin;

public class FilterRow
{
    public string Name { get; set; } = "";
    public string Passbands { get; set; } = "";
}

/// <summary>Everything the user can set; persisted as JSON next to NINA's other per-user data.</summary>
public class PlannerSettings
{
    public double FocalRatio { get; set; }
    public double PixelUm { get; set; } = 3.76;
    public double Throughput { get; set; } = 0.75;
    public double Gain { get; set; } = 100;
    public double FillPercent { get; set; } = 50;
    public double MinExposure { get; set; } = 1;
    public double MaxExposure { get; set; } = 10;
    public double SkyOffsetMag { get; set; }
    public double? Lat { get; set; }
    public double? Lon { get; set; }
    public double? ElevM { get; set; }
    public List<FilterRow> Filters { get; set; } = new()
    {
        new() { Name = "L", Passbands = "552.5/265/0.95" },
        new() { Name = "R", Passbands = "642.5/95/0.95" },
        new() { Name = "G", Passbands = "535/90/0.95" },
        new() { Name = "B", Passbands = "455/110/0.95" },
        new() { Name = "Ha", Passbands = "656.3/3.5/0.9" },
        new() { Name = "OIII", Passbands = "500.7/4/0.9" },
        new() { Name = "SII", Passbands = "671.6/4/0.9" },
    };
}

public class PlannerViewModel : INotifyPropertyChanged
{
    readonly IProfileService profile;
    readonly PlannerSettings s;
    public static string SettingsPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NINA", "SkyFlatPlanner", "settings.json");

    public double FocalRatio { get => s.FocalRatio; set => s.FocalRatio = value; }
    public double PixelUm { get => s.PixelUm; set => s.PixelUm = value; }
    public double Throughput { get => s.Throughput; set => s.Throughput = value; }
    public double Gain { get => s.Gain; set => s.Gain = value; }
    public double FillPercent { get => s.FillPercent; set => s.FillPercent = value; }
    public double MinExposure { get => s.MinExposure; set => s.MinExposure = value; }
    public double MaxExposure { get => s.MaxExposure; set => s.MaxExposure = value; }
    public double SkyOffsetMag { get => s.SkyOffsetMag; set => s.SkyOffsetMag = value; }
    public double? Lat { get => s.Lat; set => s.Lat = value; }
    public double? Lon { get => s.Lon; set => s.Lon = value; }
    public double? ElevM { get => s.ElevM; set => s.ElevM = value; }
    public ObservableCollection<FilterRow> Filters { get; }
    public string Status { get; private set; } = "";
    public string TableText { get; private set; } = "";
    public string OpticsText { get; private set; } = "";
    public ICommand RefreshCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ImportCommand { get; }

    public PlannerViewModel(IProfileService profileService)
    {
        profile = profileService;
        s = Load();
        Filters = new ObservableCollection<FilterRow>(s.Filters ?? new List<FilterRow>());
        RefreshCommand = new Cmd(_ => Refresh());
        AddCommand = new Cmd(_ => { Filters.Add(new FilterRow { Name = "New", Passbands = "550/100/0.95" }); Refresh(); });
        RemoveCommand = new Cmd(o => { if (o is FilterRow r) { Filters.Remove(r); Refresh(); } });
        ImportCommand = new Cmd(_ => Import());
        Refresh();
    }

    System.Windows.Threading.DispatcherTimer timer;

    /// <summary>Keeps "Now" and "Sun now" current; created on first use because the WPF Application may not exist yet in the constructor.</summary>
    void EnsureTimer()
    {
        var d = System.Windows.Application.Current?.Dispatcher;
        if (timer != null || d == null) return;
        timer = new System.Windows.Threading.DispatcherTimer(System.Windows.Threading.DispatcherPriority.Background, d) { Interval = TimeSpan.FromMinutes(1) };
        timer.Tick += (_, _) => Refresh(false);
        timer.Start();
    }

    static PlannerSettings Load()
    {
        try { if (File.Exists(SettingsPath)) return JsonSerializer.Deserialize<PlannerSettings>(File.ReadAllText(SettingsPath)) ?? new(); }
        catch (Exception e) { Logger.Warning("SkyFlat: could not read settings, using defaults: " + e.Message); }
        return new();
    }

    void Save()
    {
        s.Filters = Filters.ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        var tmp = SettingsPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(tmp, SettingsPath, true); // atomic enough: a crash never leaves a truncated settings.json
    }

    void Import()
    {
        try
        {
            foreach (var f in profile.ActiveProfile.FilterWheelSettings.FilterWheelFilters)
                if (!string.IsNullOrWhiteSpace(f.Name) && !Filters.Any(x => x.Name == f.Name))
                    Filters.Add(new FilterRow { Name = f.Name, Passbands = "550/100/0.95" });
            Refresh();
        }
        catch (Exception e) { Set("Import failed: " + e.Message, "", ""); }
    }

    public void Refresh(bool log = true)
    {
        if (log)
        {
            try { Save(); }
            catch (Exception e) { Logger.Warning("SkyFlat: could not save settings: " + e.Message); }
        }
        EnsureTimer();
        try
        {
            var p = profile.ActiveProfile;
            if ((s.Lat is null) != (s.Lon is null)) { Set("Enter both site latitude and longitude, or leave both blank to use the NINA profile.", "", ""); return; }
            double lat = s.Lat ?? p.AstrometrySettings.Latitude, lon = s.Lon ?? p.AstrometrySettings.Longitude;
            double elev = s.ElevM ?? p.AstrometrySettings.Elevation;
            double fr = s.FocalRatio > 0 ? s.FocalRatio : p.TelescopeSettings.FocalRatio;
            if (!(fr > 0 && double.IsFinite(fr))) { Set("Set the focal ratio (the NINA profile has none).", "", ""); return; }
            if (!(Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180) || (s.Lat is null && lat == 0 && lon == 0)) { Set("Set a valid site latitude/longitude (the NINA profile has none, or it is out of range).", "", ""); return; }
            if (!(s.PixelUm >= 0.5 && s.PixelUm <= 50 && s.Throughput > 0 && s.Throughput <= 1 && s.FillPercent > 0 && s.FillPercent <= 100 && s.MinExposure > 0 && s.MaxExposure > s.MinExposure
                  && s.Gain >= 0 && s.Gain <= 600 && new[] { s.PixelUm, s.Throughput, s.FillPercent, s.MinExposure, s.MaxExposure, s.Gain, s.SkyOffsetMag }.All(double.IsFinite)))
            { Set("Check the numbers: pixel 0.5-50 um, throughput 0-1, target % 1-100, gain 0-600, and min < max exposure.", "", ""); return; }
            double pressure = 1013.25 * Math.Pow(1 - 2.25577e-5 * Math.Clamp(double.IsNaN(elev) ? 0 : elev, -400, 9000), 5.25588);
            var rig = new Rig(fr, s.PixelUm, s.Throughput, s.Gain, s.FillPercent / 100, s.SkyOffsetMag, pressure);
            var now = DateTime.UtcNow;
            var rows = Planner.Plan(rig, s.MinExposure, s.MaxExposure, Filters.Select(f => new FilterDef(f.Name ?? "", f.Passbands ?? "")), lat, lon, now, TimeZoneInfo.Local);
            var sb = new StringBuilder();
            int wName = Math.Max(6, rows.Max(r => r.Name.Length)) + 2, wNow = Math.Max(3, rows.Max(r => r.Now.Length)) + 2,
                wWin = Math.Max(22, rows.Max(r => r.Window.Length)) + 2, wDusk = Math.Max(4, rows.Max(r => r.Dusk.Length)) + 2;
            sb.AppendLine("Filter".PadRight(wName) + "Now".PadRight(wNow) + "Window (Sun elevation)".PadRight(wWin) + "Dusk".PadRight(wDusk) + "Dawn");
            foreach (var r in rows) sb.AppendLine(r.Name.PadRight(wName) + r.Now.PadRight(wNow) + r.Window.PadRight(wWin) + r.Dusk.PadRight(wDusk) + r.Dawn);
            double sun = Sun.Elevation(now, lat, lon);
            string optics = $"f/{fr:0.0#}, {s.PixelUm:0.##} um, gain {s.Gain:0}, site {lat:0.00},{lon:0.00} {elev:0} m ({pressure:0} hPa); Sun now {sun:0.0}°; exposure {s.MinExposure:0.##}-{s.MaxExposure:0.##} s at {s.FillPercent:0}%";
            Set("Zenith estimate, accurate to about a factor of 2 (more above -5°); '?' marks extrapolated values. Times are local.", sb.ToString(), optics);
            if (log) Logger.Info("SkyFlat: " + optics + "\n" + sb);
        }
        catch (Exception e) { Logger.Error("SkyFlat: refresh failed", e); Set("Failed: " + e.Message, "", ""); }
    }

    void Set(string status, string table, string optics)
    {
        Status = status; TableText = table; OpticsText = optics;
        Raise(nameof(Status)); Raise(nameof(TableText)); Raise(nameof(OpticsText));
    }

    public event PropertyChangedEventHandler PropertyChanged;
    void Raise([CallerMemberName] string n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));

    sealed class Cmd : ICommand
    {
        readonly Action<object> run;
        public Cmd(Action<object> run) { this.run = run; }
        public event EventHandler CanExecuteChanged { add { } remove { } }
        public bool CanExecute(object o) => true;
        public void Execute(object o) => run(o);
    }
}
