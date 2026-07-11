using System.Windows;
using App.UI.Services;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace App.UI;

public partial class MainWindow : FluentWindow
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
    {
        bool switchingToDark = ApplicationThemeManager.GetAppTheme() != ApplicationTheme.Dark;

        ParchmentThemeService.Apply(switchingToDark ? ApplicationTheme.Dark : ApplicationTheme.Light);

        ThemeToggleButton.Content = switchingToDark ? "Switch to light mode" : "Switch to dark mode";
    }
}
