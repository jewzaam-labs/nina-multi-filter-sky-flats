using System.ComponentModel.Composition;
using NINA.Plugin;
using NINA.Plugin.Interfaces;
using NINA.Profile.Interfaces;

namespace SkyFlat.Plugin;

/// <summary>Plugin manifest. Owns the view model shared by the dockable panel.</summary>
[Export(typeof(IPluginManifest))]
public class SkyFlatPlugin : PluginBase
{
    public static PlannerViewModel Model { get; private set; }

    [ImportingConstructor]
    public SkyFlatPlugin(IProfileService profileService)
    {
        Model = new PlannerViewModel(profileService);
    }
}
