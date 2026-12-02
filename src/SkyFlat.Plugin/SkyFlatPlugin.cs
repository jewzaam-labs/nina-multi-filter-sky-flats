using System.ComponentModel.Composition;
using NINA.Plugin;
using NINA.Plugin.Interfaces;
using NINA.Equipment.Interfaces.Mediator;
using NINA.Profile.Interfaces;

namespace SkyFlat.Plugin;

/// <summary>Plugin manifest. Owns the view model shared by the dockable panel.</summary>
[Export(typeof(IPluginManifest))]
public class SkyFlatPlugin : PluginBase
{
    static PlannerViewModel model;
    static readonly object gate = new();
    /// <summary>Shared by the manifest and the dockable, whichever MEF builds first.</summary>
    public static PlannerViewModel GetModel(IProfileService ps) { lock (gate) return model ??= new PlannerViewModel(ps); }

    [ImportingConstructor]
    public SkyFlatPlugin(IProfileService profileService, IFilterWheelMediator filterWheelMediator)
    {
        GetModel(profileService).Wheel = filterWheelMediator;
    }

    public override Task Teardown()
    {
        model?.Stop();
        return base.Teardown();
    }
}
