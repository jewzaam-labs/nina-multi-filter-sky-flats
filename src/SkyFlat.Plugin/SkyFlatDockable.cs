using System.ComponentModel.Composition;
using System.Windows;
using NINA.Profile.Interfaces;
using NINA.WPF.Base.ViewModel;

namespace SkyFlat.Plugin;

[Export(typeof(NINA.Equipment.Interfaces.ViewModel.IDockableVM))]
public class SkyFlatDockable : DockableVM
{
    public PlannerViewModel Model => SkyFlatPlugin.Model;

    [ImportingConstructor]
    public SkyFlatDockable(IProfileService profileService) : base(profileService)
    {
        Title = "Sky Flat Planner";
        var dict = new ResourceDictionary { Source = new Uri("SkyFlat.Plugin;component/DockableTemplates.xaml", UriKind.RelativeOrAbsolute) };
        ImageGeometry = (System.Windows.Media.GeometryGroup)dict["SkyFlat_Icon"];
        ImageGeometry.Freeze();
    }
}
