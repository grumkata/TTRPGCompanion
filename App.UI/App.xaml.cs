using System.Windows;
using App.UI.Services;
using Wpf.Ui.Appearance;

namespace App.UI;

public partial class CompanionApp : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Goes through ParchmentThemeService rather than trusting the App.xaml
        // markup alone, so the maroon accent is set correctly from the very
        // first frame instead of showing WPF-UI's own default blue until the
        // first toggle.
        ParchmentThemeService.Apply(ApplicationTheme.Light);
    }
}
