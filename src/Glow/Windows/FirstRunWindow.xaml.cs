using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Glow.Models;
using Glow.Services;

namespace Glow.Windows;

public partial class FirstRunWindow : Window
{
    private readonly Settings _settings;
    private readonly List<ProviderPreset> _byok = new();
    private readonly List<RadioButton> _providerRadios = new();
    private readonly Dictionary<string, RadioButton> _themeButtons = new();
    private int _step;

    private RadioButton CustomRadio = null!;
    private StackPanel ProviderList = null!;
    private StackPanel CustomBody = null!;
    private PasswordBox KeyBox = null!;
    private TextBox CustomUrlBox = null!;
    private TextBox CustomModelBox = null!;

    public FirstRunWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        _byok = ProviderRegistry.Providers.Where(p => p.Id != "free").ToList();
        ShowStep(0);
    }

    private void ShowStep(int step)
    {
        _step = step;
        StepLabel.Text = $"Step {step + 1} of 3";
        BackButton.IsEnabled = step > 0;
        NextButton.Content = step == 2 ? "Finish — Open Glow" : "Next";

        switch (step)
        {
            case 0: ShowWelcome(); break;
            case 1: ShowTheme(); break;
            case 2: ShowProvider(); break;
        }
    }

    private void ShowWelcome()
    {
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        stack.Children.Add(new TextBlock
        {
            Text = "Glow",
            FontSize = 64,
            FontWeight = FontWeights.Bold,
            Foreground = ThemeService.Brush("Accent"),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        stack.Children.Add(new TextBlock
        {
            Text = "AI code editor for Windows",
            FontSize = 22,
            Margin = new Thickness(0, 4, 0, 28),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        stack.Children.Add(new TextBlock
        {
            Text = "AI models are built in and work without keys.\nAdd your own key (BYOK) to unlock GPT-4o, Claude, Gemini and hundreds of other models.",
            FontSize = 14,
            Foreground = ThemeService.Brush("TextSecondary"),
            TextWrapping = TextWrapping.Wrap,
            HorizontalAlignment = HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center
        });
        stack.Children.Add(new TextBlock
        {
            Text = "Let's set up Glow to your taste — it takes 30 seconds.",
            FontSize = 13,
            Foreground = ThemeService.Brush("TextSecondary"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 24, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center
        });
        StepHost.Content = stack;
    }

    private void ShowTheme()
    {
        var panel = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        panel.Children.Add(new TextBlock
        {
            Text = "Choose a theme",
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 20)
        });

        var grid = new Grid { HorizontalAlignment = HorizontalAlignment.Center };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dark = MakeThemeCard("Dark", "#FF1E1E2E", "#FF8B7CF6");
        var light = MakeThemeCard("Light", "#FFF7F7FA", "#FF6C5CE7");
        Grid.SetColumn(light, 2);
        grid.Children.Add(dark);
        grid.Children.Add(light);
        panel.Children.Add(grid);

        _themeButtons.Clear();
        _themeButtons["dark"] = (RadioButton)dark.Tag;
        _themeButtons["light"] = (RadioButton)light.Tag;
        _themeButtons[_settings.Theme.ToLowerInvariant() == "light" ? "light" : "dark"].IsChecked = true;

        StepHost.Content = panel;
    }

    private FrameworkElement MakeThemeCard(string name, string bgHex, string accentHex)
    {
        var border = new Border
        {
            Width = 220,
            Height = 150,
            CornerRadius = new CornerRadius(14),
            Background = ThemeService.Brush("PanelBackground"),
            BorderBrush = ThemeService.Brush("BorderBrush"),
            BorderThickness = new Thickness(1),
            Padding = new Thickness(14)
        };
        var radio = new RadioButton
        {
            Content = name,
            FontSize = 15,
            FontWeight = FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Top
        };
        var swatch = new Border
        {
            Margin = new Thickness(0, 24, 0, 0),
            Height = 70,
            CornerRadius = new CornerRadius(10),
            Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(bgHex))
        };
        swatch.Child = new Grid
        {
            Children =
            {
                new Border
                {
                    Width = 26,
                    Height = 14,
                    CornerRadius = new CornerRadius(4),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(10, 0, 0, 10),
                    Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(accentHex))
                },
                new Border
                {
                    Width = 70,
                    Height = 10,
                    CornerRadius = new CornerRadius(3),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, 12, 12),
                    Background = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(accentHex))
                }
            }
        };
        var stack = new StackPanel();
        stack.Children.Add(radio);
        stack.Children.Add(swatch);
        border.Child = stack;
        border.Tag = radio;
        return border;
    }

    private void ShowProvider()
    {
        var root = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var panel = new StackPanel();
        root.Content = panel;

        panel.Children.Add(new TextBlock
        {
            Text = "Choose your AI source",
            FontSize = 26,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 6)
        });
        panel.Children.Add(new TextBlock
        {
            Text = "Pick free models right now or connect your own key (BYOK).",
            FontSize = 13,
            Foreground = ThemeService.Brush("TextSecondary"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 14)
        });

        ProviderList = new StackPanel();
        panel.Children.Add(ProviderList);

        _providerRadios.Add(AddProviderOption(ProviderRegistry.Providers[0]));
        foreach (var p in _byok) _providerRadios.Add(AddProviderOption(p));

        var customPanel = new StackPanel { Margin = new Thickness(20, 6, 0, 0) };
        CustomRadio = new RadioButton
        {
            Content = "Custom server (OpenAI-compatible API)",
            FontSize = 14,
            GroupName = "prov"
        };
        CustomRadio.Checked += (_, _) => ToggleKeyFields();
        customPanel.Children.Add(CustomRadio);
        CustomBody = new StackPanel { Margin = new Thickness(24, 8, 0, 0) };
        CustomBody.Children.Add(new TextBlock { Text = "Base URL", Foreground = ThemeService.Brush("TextSecondary"), Margin = new Thickness(0, 0, 0, 4) });
        CustomUrlBox = MakeTextBox("http://localhost:11434/v1");
        CustomBody.Children.Add(CustomUrlBox);
        CustomBody.Children.Add(new TextBlock { Text = "Model", Foreground = ThemeService.Brush("TextSecondary"), Margin = new Thickness(10, 10, 0, 4) });
        CustomModelBox = MakeTextBox("llama3");
        CustomBody.Children.Add(CustomModelBox);
        CustomBody.Visibility = Visibility.Collapsed;
        customPanel.Children.Add(CustomBody);
        ProviderList.Children.Add(customPanel);

        panel.Children.Add(new TextBlock
        {
            Text = "API key (BYOK)",
            Foreground = ThemeService.Brush("TextSecondary"),
            FontSize = 12,
            Margin = new Thickness(0, 10, 0, 4)
        });
        panel.Children.Add(new Border
        {
            Background = ThemeService.Brush("PanelBackgroundAlt"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 0),
            Child = KeyBox = new PasswordBox
            {
                Height = 34,
                FontSize = 13,
                IsEnabled = false
            }
        });

        _providerRadios[0].IsChecked = true;
        ToggleKeyFields();
        StepHost.Content = root;
    }

    private RadioButton AddProviderOption(ProviderPreset p)
    {
        var border = new Border
        {
            Background = ThemeService.Brush("PanelBackgroundAlt"),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12),
            Margin = new Thickness(0, 0, 0, 8)
        };
        var radio = new RadioButton
        {
            Content = p.Display,
            FontSize = 14,
            FontWeight = FontWeights.SemiBold,
            Tag = p,
            GroupName = "prov"
        };
        var stack = new StackPanel();
        stack.Children.Add(radio);
        stack.Children.Add(new TextBlock
        {
            Text = p.Description,
            FontSize = 12,
            Foreground = ThemeService.Brush("TextSecondary"),
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(24, 4, 0, 0)
        });
        border.Child = stack;
        ProviderList.Children.Add(border);
        return radio;
    }

    private TextBox MakeTextBox(string placeholder)
    {
        var box = new TextBox
        {
            Height = 32,
            FontSize = 13,
            Padding = new Thickness(6, 4, 6, 4)
        };
        if (!string.IsNullOrEmpty(placeholder)) box.Text = placeholder;
        return box;
    }

    private void ToggleKeyFields()
    {
        var customSelected = CustomRadio.IsChecked == true;
        KeyBox.IsEnabled = !customSelected;
        CustomBody.Visibility = customSelected ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_step < 2)
        {
            SaveSelections();
            ShowStep(_step + 1);
            return;
        }
        Finish();
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        if (_step > 0) ShowStep(_step - 1);
    }

    private void Finish()
    {
        SaveSelections();
        _settings.FirstRunDone = true;
        SettingsService.Save(_settings);
        DialogResult = true;
        Close();
    }

    private void SaveSelections()
    {
        foreach (var kv in _themeButtons)
        {
            if (kv.Value.IsChecked == true)
            {
                _settings.Theme = kv.Key == "dark" ? "Dark" : "Light";
                ThemeService.Apply(_settings.Theme);
                break;
            }
        }

        if (CustomRadio != null && CustomRadio.IsChecked == true)
        {
            _settings.ProviderId = "custom";
            _settings.CustomBaseUrl = CustomUrlBox.Text.Trim();
            _settings.CustomModel = CustomModelBox.Text.Trim();
            _settings.ModelId = CustomModelBox.Text.Trim();
        }
        else if (_providerRadios.Count > 0)
        {
            var selected = _providerRadios.FirstOrDefault(r => r.IsChecked == true);
            if (selected == null)
            {
                _settings.ProviderId = "free";
                _settings.ModelId = "openai";
            }
            else
            {
                var preset = (ProviderPreset)selected.Tag;
                _settings.ProviderId = preset.Id;
                _settings.ModelId = preset.Models.Count > 0 ? preset.Models[0].Id : "";
            }
        }

        var provider = _settings.ProviderId == "custom"
            ? ProviderRegistry.GetCustom(_settings.CustomBaseUrl, _settings.CustomModel)
            : ProviderRegistry.Get(_settings.ProviderId);
        if (provider.RequiresKey && KeyBox != null && !string.IsNullOrWhiteSpace(KeyBox.Password))
            SettingsService.SetKey(_settings.ProviderId, KeyBox.Password);

        SettingsService.Save(_settings);
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        _settings.FirstRunDone = true;
        SaveSelections();
        base.OnClosing(e);
    }
}