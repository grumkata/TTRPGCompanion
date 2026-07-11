using System;
using System.Windows;
using System.Windows.Media;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace App.UI.Services;

/// <summary>
/// Applies and toggles the custom parchment theme. Wraps three things that
/// otherwise have to be called in a specific order every time the theme
/// changes: WPF-UI's own <see cref="ApplicationThemeManager"/> (swaps its
/// built-in Light/Dark color set), our own Themes/Parchment*.xaml dictionary
/// (the actual palette), and <see cref="ApplicationAccentColorManager"/> (the
/// maroon accent) — see design doc §13.
/// </summary>
public static class ParchmentThemeService
{
    // A deep wax-seal red, shared across both light and dark mode.
    // ApplicationAccentColorManager derives appropriate tints/shades per
    // theme from this single color, rather than us hand-picking every variant.
    private static readonly Color AccentColor = Color.FromRgb(0x7B, 0x2D, 0x26);

    public static void Apply(ApplicationTheme theme)
    {
        // updateAccent: false — left to its default, WPF-UI's own theme switch
        // resets the accent back to the Windows system accent color on every
        // call, which would silently undo our maroon on the first toggle.
        ApplicationThemeManager.Apply(theme, WindowBackdropType.None, updateAccent: false);

        SwapParchmentDictionary(theme);

        // Re-apply our accent explicitly now that the theme dictionaries have settled.
        ApplicationAccentColorManager.Apply(AccentColor, theme);
    }

    private static void SwapParchmentDictionary(ApplicationTheme theme)
    {
        string source = theme == ApplicationTheme.Dark
            ? "Themes/ParchmentDark.xaml"
            : "Themes/ParchmentLight.xaml";

        var newDictionary = new ResourceDictionary { Source = new Uri(source, UriKind.Relative) };
        var mergedDictionaries = Application.Current.Resources.MergedDictionaries;

        // Replace whichever parchment dictionary is currently loaded (identified by its
        // Source path) rather than assuming a fixed index into the merged list.
        for (int i = 0; i < mergedDictionaries.Count; i++)
        {
            if (mergedDictionaries[i].Source?.OriginalString.Contains("Parchment") == true)
            {
                mergedDictionaries[i] = newDictionary;
                return;
            }
        }

        // First call: App.xaml's own copy hasn't been found under a matching path
        // for some reason (or this ever runs before app resources are set up) —
        // fall back to just adding it.
        mergedDictionaries.Add(newDictionary);
    }
}
