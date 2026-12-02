using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;
using NINA.Core.Utility;
using NINA.Equipment.Interfaces.Mediator;
using NINA.Profile.Interfaces;
using SkyFlat.Core;

namespace SkyFlat.Plugin;

/// <summary>Test hook: SKYFLAT_FAKE_UTC=2026-12-02T21:30:00Z makes the plugin's clock start at that instant and run in real time.</summary>
public static class SkyClock
{
    static SkyClock()
    {
        if (Environment.GetEnvironmentVariable("SKYFLAT_FAKE_UTC") is { Length: > 0 } v) Logger.Warning("SkyFlat: TEST CLOCK ACTIVE (SKYFLAT_FAKE_UTC=" + v + "); remove the variable for real runs");
    }

    static readonly DateTime start = DateTime.UtcNow;
    static readonly DateTime? fake = DateTime.TryParse(Environment.GetEnvironmentVariable("SKYFLAT_FAKE_UTC"), null,
        System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t : null;
    public static DateTime UtcNow => fake is { } f ? f + (DateTime.UtcNow - start) : DateTime.UtcNow;
}

public record KindItem(FilterKind Kind, string Label);

public class FilterRow : INotifyPropertyChanged
{
    FilterKind kind;
    public string Name { get; set; } = "";
    public double WidthNm { get; set; } = 5;
    /// <summary>Included in the panel's run plan.</summary>
    public bool InPlan { get; set; } = true;
    /// <summary>Manual Sun elevation (deg) where this filter's window opens / closes; blank uses the sky model.</summary>
    public double? OpenElevation { get; set; }
    public double? CloseElevation { get; set; }
    public FilterKind Kind
    {
        get => kind;
        set { kind = value; PropertyChanged?.Invoke(this, new(nameof(Kind))); PropertyChanged?.Invoke(this, new(nameof(HasWidth))); }
    }
    [JsonIgnore] public bool HasWidth => Filters.IsNarrowband(kind);
    public event PropertyChangedEventHandler PropertyChanged;
    public FilterDef ToDef() => new(Name ?? "", Kind, WidthNm, OpenElevation, CloseElevation);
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
    public double FlatsPerFilter { get; set; } = 15;
    public double FilterChangeSeconds { get; set; } = 10;
    public double FocusSeconds { get; set; } = 5;
    public double DownloadSeconds { get; set; } = 1;
    public double TrialFrames { get; set; } = 2;
    /// <summary>Measured filter change seconds per ordered pair, key "from>to".</summary>
    public Dictionary<string, double> Transitions { get; set; } = new();
    public double? Lat { get; set; }
    public double? Lon { get; set; }
    public double? ElevM { get; set; }
    public List<FilterRow> Filters { get; set; } = new()
    {
        new() { Name = "L", Kind = FilterKind.Luminance },
        new() { Name = "R", Kind = FilterKind.Red },
        new() { Name = "G", Kind = FilterKind.Green },
        new() { Name = "B", Kind = FilterKind.Blue },
        new() { Name = "Ha", Kind = FilterKind.Ha },
        new() { Name = "OIII", Kind = FilterKind.OIII },
        new() { Name = "SII", Kind = FilterKind.SII },
    };
}

/// <summary>Validated inputs shared by the panel and the sequencer instruction.</summary>
public record RunContext(Rig Rig, double MinExposure, double MaxExposure, double Lat, double Lon, Func<double, double> Horizon, int Gain, double FillFraction, double Elevation);

public class PlannerViewModel : INotifyPropertyChanged
{
    readonly IProfileService profile;
    PlannerSettings s = new();
    Guid currentId;
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    static string Dir => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NINA", "SkyFlatPlanner");
    /// <summary>One settings file per NINA profile, so each rig keeps its own optics, site and filters.</summary>
    string SettingsPath => Path.Combine(Dir, $"settings-{currentId}.json");
    static string LegacyPath => Path.Combine(Dir, "settings.json");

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
    public double FlatsPerFilter { get => s.FlatsPerFilter; set => s.FlatsPerFilter = value; }
    public double FilterChangeSeconds { get => s.FilterChangeSeconds; set => s.FilterChangeSeconds = value; }
    public double FocusSeconds { get => s.FocusSeconds; set => s.FocusSeconds = value; }
    public double DownloadSeconds { get => s.DownloadSeconds; set => s.DownloadSeconds = value; }
    public double TrialFrames { get => s.TrialFrames; set => s.TrialFrames = value; }
    public ObservableCollection<FilterRow> Filters { get; } = new();
    public IReadOnlyList<KindItem> KindChoices { get; } = Enum.GetValues<FilterKind>().Select(k => new KindItem(k, Core.Filters.Label(k))).ToList();
    public IReadOnlyList<double> WidthChoices => Core.Filters.WidthChoices;
    public string Status { get; private set; } = "";
    public string TableText { get; private set; } = "";
    public string OpticsText { get; private set; } = "";
    public string RunPlanText { get; private set; } = "";
    public ICommand RefreshCommand { get; }
    public ICommand AddCommand { get; }
    public ICommand RemoveCommand { get; }
    public ICommand ImportCommand { get; }
    public ICommand MeasureCommand { get; }
    /// <summary>Set by the plugin manifest; used by the panel's filter change measurement.</summary>
    public IFilterWheelMediator Wheel { get; set; }

    /// <summary>Stops the refresh timer (plugin unload).</summary>
    public void Stop() { timer?.Stop(); timer = null; }

    public PlannerViewModel(IProfileService profileService)
    {
        profile = profileService;
        RefreshCommand = new Cmd(_ => Refresh());
        AddCommand = new Cmd(_ => { Filters.Add(new FilterRow { Name = "New" }); Refresh(); });
        RemoveCommand = new Cmd(o => { if (o is FilterRow r) { Filters.Remove(r); Refresh(); } });
        ImportCommand = new Cmd(_ => Import());
        MeasureCommand = new Cmd(async _ => await MeasureAsync());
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

    /// <summary>Loads this profile's settings (falling back to the pre-profile settings.json once); an unreadable file is kept as .bad.</summary>
    PlannerSettings Load()
    {
        string path = File.Exists(SettingsPath) ? SettingsPath : LegacyPath;
        try { if (File.Exists(path)) return JsonSerializer.Deserialize<PlannerSettings>(File.ReadAllText(path), Json) ?? new(); }
        catch (Exception e)
        {
            Logger.Warning("SkyFlat: could not read settings, using defaults (old file kept as .bad): " + e.Message);
            try { File.Move(path, path + ".bad", true); } catch { }
        }
        return new();
    }

    /// <summary>Switches to the settings of the active NINA profile when it changed.</summary>
    void SyncProfile()
    {
        var id = profile.ActiveProfile.Id;
        if (id == currentId) return;
        if (currentId != Guid.Empty) { try { Save(); } catch { } }
        currentId = id;
        lastSaved = null;
        s = Load();
        Filters.Clear();
        foreach (var f in s.Filters ?? new List<FilterRow>()) Filters.Add(f);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty)); // every bound value changed
    }

    readonly List<WeakReference<PlannedSkyFlats>> instructions = new();
    /// <summary>Instructions register so their tick-boxes follow the panel's filter list.</summary>
    public void Register(PlannedSkyFlats p) { lock (instructions) instructions.Add(new(p)); }

    string lastSaved;

    /// <summary>Writes settings only when they changed (called every minute by the timer, so edits persist without a Recalculate).</summary>
    void Save()
    {
        s.Filters = Filters.ToList();
        var json = JsonSerializer.Serialize(s, Json);
        if (json == lastSaved) return;
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath));
        var tmp = SettingsPath + ".tmp";
        File.WriteAllText(tmp, json);
        File.Move(tmp, SettingsPath, true); // atomic enough: a crash never leaves a truncated settings.json
        lastSaved = json;
    }

    void Import()
    {
        try
        {
            foreach (var f in profile.ActiveProfile.FilterWheelSettings.FilterWheelFilters)
                if (!string.IsNullOrWhiteSpace(f.Name) && !Filters.Any(x => x.Name == f.Name))
                {
                    var (kind, width) = Core.Filters.Detect(f.Name);
                    Filters.Add(new FilterRow { Name = f.Name, Kind = kind, WidthNm = width is null ? 5 : Core.Filters.WidthChoices.OrderBy(w => Math.Abs(w - width.Value)).First() });
                }
            Refresh();
        }
        catch (Exception e) { Set("Import failed: " + e.Message, "", ""); }
    }

    bool measuring;

    /// <summary>Changes through every filter in the NINA wheel twice, times each change and stores the slowest. Includes any focus-offset move NINA makes as part of the change.</summary>
    async Task MeasureAsync()
    {
        if (measuring) return;
        measuring = true;
        try
        {
            var filters = profile.ActiveProfile.FilterWheelSettings.FilterWheelFilters.ToList();
            if (Wheel == null || !Wheel.GetInfo().Connected) { Set("Connect the filter wheel in NINA first.", TableText, OpticsText); return; }
            // The plan's filter order (dusk order; the dawn order is its reverse), so the pairs measured are the pairs the run will change between.
            var order = new List<string>();
            if (TryBuildContext(out var ctx, out _))
                order = Scheduler.Order(ctx.Rig, ctx.MinExposure, ctx.MaxExposure, Filters.Where(f => f.InPlan).Select(f => f.ToDef()), true).Steps.Select(x => x.Filter.Name).ToList();
            else order = Filters.Where(f => f.InPlan).Select(f => f.Name).ToList();
            var chain = order.Select(n => filters.FirstOrDefault(f => f.Name == n)).Where(f => f != null).ToList();
            if (chain.Count < 2) { Set("Need at least two In-plan filters that also exist in the NINA filter wheel list (names must match).", TableText, OpticsText); return; }
            var measured = new Dictionary<string, double>();
            async Task<double> Change(NINA.Core.Model.Equipment.FilterInfo f)
            {
                Set($"Measuring filter change to {f.Name}...", TableText, OpticsText);
                var sw = System.Diagnostics.Stopwatch.StartNew();
                await Wheel.ChangeFilter(f, CancellationToken.None, new Progress<NINA.Core.Model.ApplicationStatus>());
                return sw.Elapsed.TotalSeconds;
            }
            await Change(chain[0]); // get onto the first filter; this move is not a plan transition
            for (int i = 1; i < chain.Count; i++) measured[PlanTiming.Key(chain[i - 1].Name, chain[i].Name)] = await Change(chain[i]);                    // dusk order
            for (int i = chain.Count - 2; i >= 0; i--) measured[PlanTiming.Key(chain[i + 1].Name, chain[i].Name)] = await Change(chain[i]);                // dawn order
            foreach (var kv in measured) { s.Transitions[kv.Key] = Math.Round(kv.Value, 1); Logger.Info($"SkyFlat: filter change {kv.Key} took {kv.Value:0.0} s"); }
            double slowest = measured.Values.Max();
            s.FilterChangeSeconds = Math.Ceiling(slowest); // used for pairs that were not measured
            Raise(nameof(FilterChangeSeconds));            Refresh();
            Set($"Measured {measured.Count} filter changes in plan order (slowest {slowest:0.0} s); each pair is used in the run plan.", TableText, OpticsText);
        }
        catch (Exception e) { Logger.Error("SkyFlat: measuring filter changes failed", e); Set("Measuring failed: " + e.Message, TableText, OpticsText); }
        finally { measuring = false; }
    }

    /// <summary>Validates the settings and the NINA profile; on failure returns false and a message for the user.</summary>
    public bool TryBuildContext(out RunContext ctx, out string error)
    {
        ctx = null; error = null;
        var p = profile.ActiveProfile;
        if ((s.Lat is null) != (s.Lon is null)) { error = "Enter both site latitude and longitude, or leave both blank to use the NINA profile."; return false; }
        double lat = s.Lat ?? p.AstrometrySettings.Latitude, lon = s.Lon ?? p.AstrometrySettings.Longitude;
        double elev = s.ElevM ?? p.AstrometrySettings.Elevation;
        double fr = s.FocalRatio > 0 ? s.FocalRatio : p.TelescopeSettings.FocalRatio;
        if (!(fr > 0 && double.IsFinite(fr))) { error = "Set the focal ratio (the NINA profile has none)."; return false; }
        if (!(Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180) || (s.Lat is null && lat == 0 && lon == 0)) { error = "Set a valid site latitude/longitude (the NINA profile has none, or it is out of range)."; return false; }
        if (!(s.PixelUm >= 0.5 && s.PixelUm <= 50 && s.Throughput > 0 && s.Throughput <= 1 && s.FillPercent > 0 && s.FillPercent <= 100 && s.MinExposure > 0 && s.MaxExposure > s.MinExposure
              && s.Gain >= 0 && s.Gain <= 600 && new[] { s.PixelUm, s.Throughput, s.FillPercent, s.MinExposure, s.MaxExposure, s.Gain, s.SkyOffsetMag }.All(double.IsFinite)))
        { error = "Check the numbers: pixel 0.5-50 um, throughput 0-1, target % 1-100, gain 0-600, and min < max exposure."; return false; }
        double pressure = 1013.25 * Math.Pow(1 - 2.25577e-5 * Math.Clamp(double.IsNaN(elev) ? 0 : elev, -400, 9000), 5.25588);
        var hz = p.AstrometrySettings.Horizon;
        Func<double, double> horizon = hz == null ? _ => 0 : az => hz.GetAltitude(az);
        ctx = new RunContext(new Rig(fr, s.PixelUm, s.Throughput, s.Gain, s.FillPercent / 100, s.SkyOffsetMag, pressure),
                             s.MinExposure, s.MaxExposure, lat, lon, horizon, (int)s.Gain, s.FillPercent / 100, double.IsNaN(elev) ? 0 : elev);
        return true;
    }

    public void Refresh(bool log = true)
    {
        try { SyncProfile(); Save(); }
        catch (Exception e) { if (log) Logger.Warning("SkyFlat: could not save settings: " + e.Message); }
        EnsureTimer();
        try
        {
            if (!TryBuildContext(out var c, out var err)) { Set(err, "", ""); return; }
            var now = SkyClock.UtcNow;
            var rows = Planner.Plan(c.Rig, c.MinExposure, c.MaxExposure, Filters.Select(f => f.ToDef()), c.Lat, c.Lon, now, TimeZoneInfo.Local);
            if (rows.Count == 0) { Set("Add a filter below.", "", ""); return; }
            var sb = new StringBuilder();
            int wName = Math.Max(6, rows.Max(r => r.Name.Length)) + 2, wNow = Math.Max(3, rows.Max(r => r.Now.Length)) + 2,
                wWin = Math.Max(22, rows.Max(r => r.Window.Length)) + 2, wDusk = Math.Max(4, rows.Max(r => r.Dusk.Length)) + 2;
            sb.AppendLine("Filter".PadRight(wName) + "Now".PadRight(wNow) + "Window (Sun elevation)".PadRight(wWin) + "Dusk".PadRight(wDusk) + "Dawn");
            foreach (var r in rows) sb.AppendLine(r.Name.PadRight(wName) + r.Now.PadRight(wNow) + r.Window.PadRight(wWin) + r.Dusk.PadRight(wDusk) + r.Dawn);
            double sun = Sun.Elevation(now, c.Lat, c.Lon);
            string optics = $"f/{c.Rig.FocalRatio:0.0#}, {c.Rig.PixelUm:0.##} um, gain {c.Rig.Gain:0}, site {c.Lat:0.00},{c.Lon:0.00} ({c.Rig.PressureHpa:0} hPa); Sun now {sun:0.0}°; exposure {c.MinExposure:0.##}-{c.MaxExposure:0.##} s at {s.FillPercent:0}%";
            RunPlanText = BuildRunPlan(c, now, sun);
            Raise(nameof(RunPlanText));
            Set("Zenith estimate for an ASI2600/IMX571-class camera, accurate to about a factor of 2 (more above -5°); '?' marks extrapolated values. The Sun elevation is what matters; clock times shift day to day.", sb.ToString(), optics);
            RebuildInstructions();
            if (log) Logger.Info("SkyFlat: " + optics + "\n" + sb);
        }
        catch (Exception e) { Logger.Error("SkyFlat: refresh failed", e); Set("Failed: " + e.Message, "", ""); }
    }

    string BuildRunPlan(RunContext c, DateTime now, double sun)
    {
        if (!(s.FlatsPerFilter >= 1 && s.FlatsPerFilter <= 200 && s.FilterChangeSeconds >= 0 && s.FocusSeconds >= 0 && s.DownloadSeconds >= 0 && s.TrialFrames >= 0 && s.TrialFrames <= 20
              && new[] { s.FlatsPerFilter, s.FilterChangeSeconds, s.FocusSeconds, s.DownloadSeconds, s.TrialFrames }.All(double.IsFinite)))
            return "Check the run plan numbers: flats per filter 1-200, timings 0 or more, trial frames 0-20.";
        var timing = new PlanTiming(s.FilterChangeSeconds, s.FocusSeconds, s.DownloadSeconds, (int)s.TrialFrames, s.Transitions);
        bool dusk = Scheduler.IsDusk(now, c.Lat, c.Lon);
        var (steps, skipped) = Scheduler.Order(c.Rig, c.MinExposure, c.MaxExposure, Filters.Where(f => f.InPlan).Select(f => f.ToDef()), dusk);
        var lines = RunPlan.Simulate(c.Rig, c.MinExposure, c.MaxExposure, steps, dusk, (int)s.FlatsPerFilter, timing, c.Lat, c.Lon, now);
        return RunPlan.Describe(lines, skipped, dusk, sun, (int)s.FlatsPerFilter, timing, TimeZoneInfo.Local, now);
    }

    /// <summary>Asks live Planned Sky Flats instructions to refresh their tick-boxes on the UI thread.</summary>
    void RebuildInstructions()
    {
        List<PlannedSkyFlats> alive;
        lock (instructions)
        {
            instructions.RemoveAll(w => !w.TryGetTarget(out _));
            alive = instructions.Select(w => w.TryGetTarget(out var p) ? p : null).Where(p => p != null).ToList();
        }
        var d = System.Windows.Application.Current?.Dispatcher;
        foreach (var p in alive) d?.BeginInvoke(new Action(p.RebuildChoices));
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
