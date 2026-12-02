using System.ComponentModel.Composition;
using System.Windows;

namespace SkyFlat.Plugin;

[Export(typeof(ResourceDictionary))]
public partial class PlannedSkyFlatsTemplates : ResourceDictionary
{
    public PlannedSkyFlatsTemplates() { InitializeComponent(); }
}
