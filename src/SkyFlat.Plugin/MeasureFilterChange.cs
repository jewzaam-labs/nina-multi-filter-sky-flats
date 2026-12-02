using System.ComponentModel.Composition;
using System.Diagnostics;
using Newtonsoft.Json;
using NINA.Core.Model;
using NINA.Core.Utility;
using NINA.Core.Utility.Notification;
using NINA.Equipment.Interfaces.Mediator;
using NINA.Profile.Interfaces;
using NINA.Sequencer.SequenceItem;
using NINA.Sequencer.SequenceItem.FilterWheel;

namespace SkyFlat.Plugin;

/// <summary>
/// Changes through every filter in the NINA wheel twice, times each change, and stores the slowest in the Sky Flat Planner
/// so the run plan can account for it. It measures the whole NINA filter change, so any focus-offset move NINA performs
/// as part of that change is included; a move NINA does afterwards is not (set "Focus s" in the panel for that).
/// </summary>
[ExportMetadata("Name", "Measure Filter Change Time")]
[ExportMetadata("Description", "Times each filter change and stores the slowest in the Sky Flat Planner")]
[ExportMetadata("Icon", "FlatWizardSVG")]
[ExportMetadata("Category", "Sky Flat Planner")]
[Export(typeof(ISequenceItem))]
[JsonObject(MemberSerialization.OptIn)]
public class MeasureFilterChange : SequenceItem
{
    readonly IProfileService profile;
    readonly IFilterWheelMediator filterWheel;

    [ImportingConstructor]
    public MeasureFilterChange(IProfileService profileService, IFilterWheelMediator filterWheelMediator)
    {
        profile = profileService; filterWheel = filterWheelMediator;
    }

    public MeasureFilterChange(MeasureFilterChange c) : this(c.profile, c.filterWheel) { CopyMetaData(c); }

    public override async Task Execute(IProgress<ApplicationStatus> progress, CancellationToken token)
    {
        var filters = profile.ActiveProfile.FilterWheelSettings.FilterWheelFilters.ToList();
        if (filters.Count < 2) throw new SequenceEntityFailedException("Measure Filter Change Time: the NINA filter wheel list needs at least two filters");
        var change = new SwitchFilter(profile, filterWheel);
        double slowest = 0;
        for (int pass = 0; pass < 2; pass++)
            foreach (var f in filters)
            {
                token.ThrowIfCancellationRequested();
                change.Filter = f;
                var sw = Stopwatch.StartNew();
                await change.Execute(progress, token);
                double s = sw.Elapsed.TotalSeconds;
                Logger.Info($"SkyFlat: filter change to {f.Name} took {s:0.0} s");
                if (!(pass == 0 && f == filters[0])) slowest = Math.Max(slowest, s); // the very first call may be a no-op if already on that filter
            }
        var model = SkyFlatPlugin.GetModel(profile);
        model.FilterChangeSeconds = Math.Ceiling(slowest);
        model.Refresh();
        Notification.ShowSuccess($"Slowest filter change {slowest:0.0} s stored in the Sky Flat Planner");
    }

    public override object Clone() => new MeasureFilterChange(this);

    public override string ToString() => $"Category: {Category}, Item: {nameof(MeasureFilterChange)}";
}
