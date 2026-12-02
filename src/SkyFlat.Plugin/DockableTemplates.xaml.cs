using System.ComponentModel.Composition;
using System.Windows;

namespace SkyFlat.Plugin;

[Export(typeof(ResourceDictionary))]
public partial class DockableTemplates : ResourceDictionary
{
    public DockableTemplates() { InitializeComponent(); }
}
