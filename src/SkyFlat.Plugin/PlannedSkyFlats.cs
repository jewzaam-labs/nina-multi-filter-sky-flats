using System.Collections.ObjectModel;
using System.ComponentModel;
using System.ComponentModel.Composition;
using Newtonsoft.Json;
using NINA.Astrometry;
using NINA.Astrometry.Interfaces;
using NINA.Core.Model;
using NINA.Core.Utility;
using NINA.Core.Utility.Notification;
using NINA.Equipment.Interfaces.Mediator;
using NINA.Profile.Interfaces;
using NINA.Sequencer.SequenceItem;
using NINA.WPF.Base.Interfaces.Mediator;
using NINA.WPF.Base.Interfaces.ViewModel;
using SkyFlat.Core;
using NinaSkyFlat = NINA.Sequencer.SequenceItem.FlatDevice.SkyFlat;

namespace SkyFlat.Plugin;

/// <summary>One tick-box in the instruction's filter list.</summary>
public class FilterChoice : INotifyPropertyChanged
{
    bool selected;
    readonly Action changed;
    public FilterChoice(string name, bool isSelected, Action changed) { Name = name; selected = isSelected; this.changed = changed; }
    public string Name { get; }
    public bool IsSelected
    {
        get => selected;
        set { selected = value; PropertyChanged?.Invoke(this, new(nameof(IsSelected))); changed(); }
    }
    public event PropertyChangedEventHandler PropertyChanged;
}

/// <summary>
/// Takes sky flats for the chosen filters in the order the Sun elevation allows: it waits for each filter's window, optionally slews
/// to the anti-solar point above the horizon, and lets NINA's own Sky Flat instruction do the closed-loop exposures and saving.
/// </summary>
[ExportMetadata("Name", "Planned Sky Flats")]
[ExportMetadata("Description", "Sky flats for the chosen filters, ordered and timed by Sun elevation, optionally slewing to the anti-solar point")]
[ExportMetadata("Icon", "FlatWizardSVG")]
[ExportMetadata("Category", "Sky Flat Planner")]
[Export(typeof(ISequenceItem))]
[JsonObject(MemberSerialization.OptIn)]
public class PlannedSkyFlats : SequenceItem
{
    readonly IProfileService profile;
    readonly ICameraMediator camera;
    readonly ITelescopeMediator telescope;
    readonly IImagingMediator imaging;
    readonly IImageSaveMediator imageSave;
    readonly IImageHistoryVM imageHistory;
    readonly IFilterWheelMediator filterWheel;
    readonly ITwilightCalculator twilight;
    List<string> selected = new();
    bool syncing;

    [ImportingConstructor]
    public PlannedSkyFlats(IProfileService profileService, ICameraMediator cameraMediator, ITelescopeMediator telescopeMediator,
                           IImagingMediator imagingMediator, IImageSaveMediator imageSaveMediator, IImageHistoryVM imageHistoryVM,
                           IFilterWheelMediator filterWheelMediator, ITwilightCalculator twilightCalculator)
    {
        profile = profileService; camera = cameraMediator; telescope = telescopeMediator; imaging = imagingMediator;
        imageSave = imageSaveMediator; imageHistory = imageHistoryVM; filterWheel = filterWheelMediator; twilight = twilightCalculator;
        Choices = new ObservableCollection<FilterChoice>();
        RebuildChoices();
        Logger.Info("SkyFlat: Planned Sky Flats instruction created");
    }

    public PlannedSkyFlats(PlannedSkyFlats c) : this(c.profile, c.camera, c.telescope, c.imaging, c.imageSave, c.imageHistory, c.filterWheel, c.twilight)
    {
        CopyMetaData(c);
        FlatsPerFilter = c.FlatsPerFilter; SlewToPointing = c.SlewToPointing; PointingAltitude = c.PointingAltitude;
        SelectedFilters = new List<string>(c.SelectedFilters);
    }

    [JsonProperty] public int FlatsPerFilter { get; set; } = 15;
    [JsonProperty] public bool SlewToPointing { get; set; }
    /// <summary>Wanted altitude of the anti-solar pointing; raised automatically to clear the horizon.</summary>
    [JsonProperty] public double PointingAltitude { get; set; } = 80;

    [JsonProperty]
    public List<string> SelectedFilters
    {
        get => selected;
        set { selected = value ?? new(); RebuildChoices(); }
    }

    /// <summary>The tick-boxes: the filters listed in the Sky Flat Planner panel.</summary>
    public ObservableCollection<FilterChoice> Choices { get; }

    void RebuildChoices()
    {
        syncing = true;
        Choices.Clear();
        foreach (var f in SkyFlatPlugin.GetModel(profile).Filters.Select(f => f.Name).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct())
            Choices.Add(new FilterChoice(f, selected.Contains(f), OnChoiceChanged));
        syncing = false;
    }

    void OnChoiceChanged()
    {
        if (syncing) return;
        var keep = selected.Where(n => Choices.All(c => c.Name != n)); // names no longer in the panel stay selected
        selected = keep.Concat(Choices.Where(c => c.IsSelected).Select(c => c.Name)).ToList();
        RaisePropertyChanged(nameof(SelectedFilters));
    }

    public override async Task Execute(IProgress<ApplicationStatus> progress, CancellationToken token)
    {
        var model = SkyFlatPlugin.GetModel(profile);
        if (!model.TryBuildContext(out var c, out var err)) throw new SequenceEntityFailedException("Planned Sky Flats: " + err);
        var chosen = model.Filters.Where(f => selected.Contains(f.Name)).Select(f => f.ToDef()).ToList();
        if (chosen.Count == 0) throw new SequenceEntityFailedException("Planned Sky Flats: tick at least one filter");
        if (FlatsPerFilter < 1) throw new SequenceEntityFailedException("Planned Sky Flats: flats per filter must be at least 1");

        bool descending = !Scheduler.IsRising(SkyClock.UtcNow, c.Lat, c.Lon);
        var (steps, skipped) = Scheduler.Order(c.Rig, c.MinExposure, c.MaxExposure, chosen, descending);
        foreach (var s in skipped) { Logger.Warning("SkyFlat: skipped " + s); Notification.ShowWarning("Sky flats skipped: " + s); }
        Logger.Info($"SkyFlat: {(descending ? "dusk" : "dawn")} run, order: " + string.Join(", ", steps.Select(s => $"{s.Filter.Name} (Sun {s.StartElevation:0.0}° to {s.EndElevation:0.0}°)")));

        foreach (var step in steps)
        {
            if (!await WaitForWindow(step, descending, c, progress, token)) continue;
            if (SlewToPointing) await Slew(c, token);
            await RunFilter(step, c, progress, token);
        }
    }

    /// <summary>Waits until the Sun reaches the filter's start elevation. False when the window has already passed.</summary>
    async Task<bool> WaitForWindow(FlatStep step, bool descending, RunContext c, IProgress<ApplicationStatus> progress, CancellationToken token)
    {
        bool logged = false;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            double e = Sun.Elevation(SkyClock.UtcNow, c.Lat, c.Lon);
            switch (Scheduler.Decide(step, descending, e))
            {
                case StepState.Go: return true;
                case StepState.Missed:
                    Logger.Warning($"SkyFlat: {step.Filter.Name} window passed (Sun {e:0.0}°), skipped");
                    Notification.ShowWarning($"Sky flats: {step.Filter.Name} window already passed, skipped");
                    return false;
            }
            if (!logged) { Logger.Info($"SkyFlat: waiting for Sun {step.StartElevation:0.0}° ({e:0.0}° now) before {step.Filter.Name}"); logged = true; }
            progress?.Report(new ApplicationStatus { Source = Name, Status = $"Waiting for Sun {step.StartElevation:0.0}° for {step.Filter.Name} (now {e:0.0}°)" });
            await Task.Delay(TimeSpan.FromSeconds(5), token);
        }
    }

    async Task Slew(RunContext c, CancellationToken token)
    {
        var sun = Sun.Position(SkyClock.UtcNow, c.Lat, c.Lon);
        var point = Pointing.Find(sun.Azimuth, PointingAltitude, c.Horizon);
        if (point is null) throw new SequenceEntityFailedException("Planned Sky Flats: no anti-solar point clears the horizon");
        var topo = new TopocentricCoordinates(Angle.ByDegree(point.Value.Az), Angle.ByDegree(point.Value.Alt), Angle.ByDegree(c.Lat), Angle.ByDegree(c.Lon), c.Elevation);
        Logger.Info($"SkyFlat: slewing to alt {point.Value.Alt:0.0}° az {point.Value.Az:0.0}°");
        if (!await telescope.SlewToCoordinatesAsync(topo, token)) throw new SequenceEntityFailedException("Planned Sky Flats: the slew failed");
    }

    async Task RunFilter(FlatStep step, RunContext c, IProgress<ApplicationStatus> progress, CancellationToken token)
    {
        var info = profile.ActiveProfile.FilterWheelSettings.FilterWheelFilters.FirstOrDefault(f => f.Name == step.Filter.Name)
            ?? throw new SequenceEntityFailedException($"Planned Sky Flats: filter '{step.Filter.Name}' is not in the NINA filter wheel list");
        var flat = new NinaSkyFlat(profile, camera, telescope, imaging, imageSave, imageHistory, filterWheel, twilight)
        {
            MinExposure = c.MinExposure, MaxExposure = c.MaxExposure, HistogramTargetPercentage = c.FillFraction
        };
        flat.GetSwitchFilterItem().Filter = info;
        flat.GetIterations().Iterations = FlatsPerFilter;
        var shot = flat.GetExposureItem();
        shot.ExposureTime = step.FirstExposure; // our prediction seeds NINA's closed loop
        shot.Gain = c.Gain;
        flat.AttachNewParent(Parent);
        Logger.Info($"SkyFlat: {step.Filter.Name} x{FlatsPerFilter}, first exposure {step.FirstExposure:0.00} s");
        await flat.Run(progress, token);
    }

    public override object Clone() => new PlannedSkyFlats(this);

    public override string ToString() => $"Category: {Category}, Item: {nameof(PlannedSkyFlats)}, Filters: {string.Join(",", selected)}, Flats: {FlatsPerFilter}, Slew: {SlewToPointing}";
}
