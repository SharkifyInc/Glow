using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Glow.Models;
using Glow.Services;

namespace Glow.Windows;

public partial class SettingsWindow : Window
{
    private readonly Settings _settings;
    private bool _loading = true;

    public SettingsWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;

        foreach (var p in ProviderRegistry.Providers)
            ProviderCombo.Items.Add(new ComboBoxItem { Content = p.Display, Tag = p.Id });
        var customItem = new ComboBoxItem { Content = "Custom server (OpenAI-compatible)", Tag = "custom" };
        ProviderCombo.Items.Add(customItem);

        var current = settings.ProviderId == "custom" ? customItem
            : ProviderCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => (string)i.Tag == settings.ProviderId);
        ProviderCombo.SelectedItem = current ?? ProviderCombo.Items.OfType<ComboBoxItem>().First();

        ThemeCombo.Items.Add(new ComboBoxItem { Content = "Dark", Tag = "Dark" });
        ThemeCombo.Items.Add(new ComboBoxItem { Content = "Light", Tag = "Light" });
        ThemeCombo.SelectedIndex = settings.Theme == "Light" ? 1 : 0;

        CustomUrlBox.Text = settings.CustomBaseUrl;
        CustomModelBox.Text = settings.CustomModel;

        RefreshProviderFields();
        _loading = false;
    }

    private void RefreshProviderFields()
    {
        var id = (string)((ComboBoxItem)ProviderCombo.SelectedItem).Tag;
        var isCustom = id == "custom";

        CustomPanel.Visibility = isCustom ? Visibility.Visible : Visibility.Collapsed;

        var provider = isCustom
            ? ProviderRegistry.GetCustom(_settings.CustomBaseUrl, _settings.CustomModel)
            : ProviderRegistry.Get(id);

        ModelCombo.Items.Clear();
        foreach (var m in provider.Models)
            ModelCombo.Items.Add(new ComboBoxItem { Content = m.Display, Tag = m.Id });
        if (ModelCombo.Items.Count == 0)
            ModelCombo.Items.Add(new ComboBoxItem { Content = "(no models)", Tag = "" });

        var match = provider.Models.FirstOrDefault(m => m.Id == _settings.ModelId);
        ModelCombo.SelectedItem = match != null
            ? ModelCombo.Items.OfType<ComboBoxItem>().First(i => (string)i.Tag == match.Id)
            : ModelCombo.Items.OfType<ComboBoxItem>().First();

        KeyBox.Password = SettingsService.GetKey(id) ?? "";
        MessageText.Text = provider.RequiresKey && string.IsNullOrEmpty(KeyBox.Password)
            ? "⚠ This provider requires an API key"
            : "";
    }

    private void Provider_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_loading || ProviderCombo.SelectedItem == null) return;
        RefreshProviderFields();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var id = (string)((ComboBoxItem)ProviderCombo.SelectedItem).Tag;
        if (id == "custom")
        {
            var url = CustomUrlBox.Text.Trim();
            var model = CustomModelBox.Text.Trim();
            if (url.Length == 0 || model.Length == 0)
            {
                MessageText.Text = "Enter Base URL and model for your server.";
                return;
            }
            _settings.ProviderId = "custom";
            _settings.CustomBaseUrl = url;
            _settings.CustomModel = model;
            _settings.ModelId = model;
        }
        else
        {
            _settings.ProviderId = id;
            _settings.ModelId = (string)((ComboBoxItem)ModelCombo.SelectedItem).Tag;
        }

        if (KeyBox.Password.Length > 0)
            SettingsService.SetKey(_settings.ProviderId, KeyBox.Password);
        else if (ProviderRegistry.Get(_settings.ProviderId).RequiresKey && _settings.ProviderId != "custom")
            SettingsService.SetKey(_settings.ProviderId, "");

        _settings.Theme = (string)((ComboBoxItem)ThemeCombo.SelectedItem).Tag;
        SettingsService.Save(_settings);
        ThemeService.Apply(_settings.Theme);
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}