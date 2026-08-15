using System;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Glow.Services;

public static class ThemeService
{
    public static bool IsDark => CurrentTheme == "Dark";

    public static string CurrentTheme { get; private set; } = "Dark";

    public static void Apply(string theme)
    {
        CurrentTheme = theme;
        var app = Application.Current;
        if (app == null) return;
        var old = app.Resources.MergedDictionaries
            .FirstOrDefault(d => d.Source != null && d.Source.OriginalString.Contains("/Themes/"));
        var uri = new Uri("pack://application:,,,/Themes/" + theme + ".xaml");
        var dict = new ResourceDictionary { Source = uri };
        if (old != null)
        {
            var i = app.Resources.MergedDictionaries.IndexOf(old);
            app.Resources.MergedDictionaries[i] = dict;
        }
        else
        {
            app.Resources.MergedDictionaries.Insert(0, dict);
        }
    }

    public static Brush Brush(string key)
    {
        var app = Application.Current;
        return (app != null && app.Resources.Contains(key) && app.Resources[key] is Brush b)
            ? b
            : Brushes.Gray;
    }
}