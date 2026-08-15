using System.Windows;
using Glow.Services;
using Glow.Windows;

namespace Glow;

public partial class App : Application
{
    private Settings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _settings = SettingsService.Load();
        ThemeService.Apply(_settings.Theme);

        if (!_settings.FirstRunDone)
        {
            var wizard = new FirstRunWindow(_settings);
            wizard.ShowDialog();
            _settings = SettingsService.Load();
        }

        var main = new MainWindow(_settings);
        MainWindow = main;
        main.Show();
    }
}