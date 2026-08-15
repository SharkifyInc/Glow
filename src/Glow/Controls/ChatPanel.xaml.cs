using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Glow.Models;
using Glow.Services;

namespace Glow.Controls;

public sealed class CodeBlock
{
    public string Text { get; set; } = "";
}

public sealed class ChatBubble : INotifyPropertyChanged
{
    private string _content = "";
    private string _reasoning = "";
    private bool _isStreaming;

    public string Role { get; }
    public string Content
    {
        get => _content;
        set { _content = value; OnChanged(nameof(Content)); }
    }
    public string Reasoning
    {
        get => _reasoning;
        set { _reasoning = value; OnChanged(nameof(Reasoning)); OnChanged(nameof(ReasoningVisibility)); }
    }
    public Visibility ReasoningVisibility => _reasoning.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    public bool IsStreaming
    {
        get => _isStreaming;
        set { _isStreaming = value; OnChanged(nameof(IsStreaming)); }
    }

    public ChatBubble(string role)
    {
        Role = role;
        IsStreaming = true;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class MarkdownBlocksConverter : System.Windows.Data.IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        var text = value as string ?? "";
        var blocks = new List<object>();
        var textPart = new StringBuilder();
        var codePart = new StringBuilder();
        var inFence = false;

        void FlushText()
        {
            if (textPart.Length == 0) return;
            blocks.Add(textPart.ToString());
            textPart.Clear();
        }

        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.TrimStart().StartsWith("```"))
            {
                if (inFence)
                {
                    inFence = false;
                    FlushText();
                    blocks.Add(new CodeBlock { Text = codePart.ToString().TrimEnd('\n') });
                    codePart.Clear();
                }
                else
                {
                    inFence = true;
                    FlushText();
                }
            }
            else if (inFence)
            {
                codePart.AppendLine(line);
            }
            else
            {
                textPart.AppendLine(line);
            }
        }
        FlushText();
        if (codePart.Length > 0)
            blocks.Add(new CodeBlock { Text = codePart.ToString().TrimEnd('\n') });
        if (blocks.Count == 0) blocks.Add("");
        return blocks;
    }

    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotSupportedException();
}

public partial class ChatPanel : UserControl
{
    public event Action<string>? InsertRequested;
    public event Action<string>? NewFileRequested;
    public event Action? SettingsRequested;
    public event Action<string>? StatusChanged;

    public Func<string?>? FileContextProvider { get; set; }

    private readonly ObservableCollection<ChatBubble> _bubbles = new();
    private readonly List<ChatMessage> _history = new();
    private readonly AiClient _client = new();
    private Settings _settings;
    private ProviderPreset _provider;
    private CancellationTokenSource? _cts;
    private bool _busy;

    public ChatPanel(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        _provider = settings.ProviderId == "custom"
            ? ProviderRegistry.GetCustom(settings.CustomBaseUrl, settings.CustomModel)
            : ProviderRegistry.Get(settings.ProviderId);
        MessagesList.ItemsSource = _bubbles;
        PopulateModelCombo();
        UpdateProviderLabel();
    }

    public void UpdateSettings(Settings settings)
    {
        _settings = settings;
        _provider = settings.ProviderId == "custom"
            ? ProviderRegistry.GetCustom(settings.CustomBaseUrl, settings.CustomModel)
            : ProviderRegistry.Get(settings.ProviderId);
        PopulateModelCombo();
        UpdateProviderLabel();
    }

    private void UpdateProviderLabel()
    {
        ProviderLabel.Text = _provider.Display + (_provider.RequiresKey && string.IsNullOrEmpty(SettingsService.GetKey(_provider.Id)) ? " · no key set" : "");
    }

    private void PopulateModelCombo()
    {
        ModelCombo.SelectionChanged -= Model_SelectionChanged;
        ModelCombo.Items.Clear();
        foreach (var m in _provider.Models)
            ModelCombo.Items.Add(new ComboBoxItem { Content = m.Display, Tag = m.Id });
        if (ModelCombo.Items.Count == 0)
            ModelCombo.Items.Add(new ComboBoxItem { Content = "(no models)", Tag = "" });

        var match = _provider.Models.FirstOrDefault(m => m.Id == _settings.ModelId);
        if (match != null)
        {
            ModelCombo.SelectedIndex = _provider.Models.IndexOf(match);
        }
        else
        {
            ModelCombo.SelectedIndex = 0;
            if (_provider.Models.Count > 0)
            {
                _settings.ModelId = _provider.Models[0].Id;
                SettingsService.Save(_settings);
            }
        }
        ModelCombo.SelectionChanged += Model_SelectionChanged;
    }

    private void Model_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ModelCombo.SelectedItem is ComboBoxItem item && item.Tag is string id && id.Length > 0)
        {
            _settings.ModelId = id;
            SettingsService.Save(_settings);
        }
    }

    private string? ApiKey => SettingsService.GetKey(_provider.Id);

    private List<string> ModelChain()
    {
        var chain = new List<string> { _settings.ModelId };
        if (_provider.Id == "free")
        {
            foreach (var m in _provider.Models)
                if (m.Id != _settings.ModelId && chain.Count < 3)
                    chain.Add(m.Id);
        }
        return chain;
    }

    private async void Send_Click(object sender, RoutedEventArgs e) => await SendAsync();

    private async void Input_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && !Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            e.Handled = true;
            await SendAsync();
        }
    }

    public async Task SendAsync()
    {
        var text = InputBox.Text.Trim();
        if (text.Length == 0 || _busy) return;

        string? context = null;
        if (ContextCheck.IsChecked == true)
            context = FileContextProvider?.Invoke();

        var messages = new List<ChatMessage>();
        messages.Add(new ChatMessage("system", SystemPrompt));
        if (!string.IsNullOrEmpty(context))
            messages.Add(new ChatMessage("user", context));
        messages.AddRange(_history.TakeLast(20));
        messages.Add(new ChatMessage("user", text));

        InputBox.Text = "";
        if (_bubbles.Count == 0) EmptyHint.Visibility = Visibility.Collapsed;
        _bubbles.Add(new ChatBubble("user") { Content = text });
        InputBox.Focus();
        await StreamAsync(messages, text);
    }

    public async Task RunAiActionAsync(string systemPrompt, string code)
    {
        if (_busy)
        {
            MessageBox.Show("Please wait — AI is busy.", "Glow", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        var shown = "AI action on code:\n\n```\n" + TruncateForDisplay(code) + "\n```";
        _bubbles.Add(new ChatBubble("user") { Content = shown });

        var messages = new List<ChatMessage>
        {
            new ChatMessage("system", systemPrompt),
            new ChatMessage("user", code)
        };
        await StreamAsync(messages, code);
    }

    private static string TruncateForDisplay(string s)
    {
        if (s.Length <= 8000) return s;
        return s.Substring(0, 8000) + "\n… (truncated for display)";
    }

    private const string SystemPrompt =
        "You are Glow, an AI assistant built into a code editor. Be concise. " +
        "Format code as markdown blocks with the language specified. Answer in the user's language.";

    private async Task StreamAsync(List<ChatMessage> messages, string userText)
    {
        _busy = true;
        UpdateBusyUi();
        var bubble = new ChatBubble("assistant");
        _bubbles.Add(bubble);
        _cts = new CancellationTokenSource();
        var content = new StringBuilder();
        var reasoning = new StringBuilder();

        StatusChanged?.Invoke("Thinking…");
        ScrollToEnd();

        try
        {
            var used = await _client.StreamChatAsync(
                _provider.BaseUrl.TrimEnd('/') + _provider.ChatPath,
                ModelChain(),
                ApiKey,
                messages,
                delta =>
                {
                    content.Append(delta);
                    bubble.Content = content.ToString();
                    ScrollToEnd();
                },
                delta =>
                {
                    if (reasoning.Length < 6000)
                    {
                        reasoning.Append(delta);
                        bubble.Reasoning = reasoning.ToString();
                    }
                },
                null,
                _cts.Token);
            bubble.IsStreaming = false;
            var suffix = _provider.Id == "free" && used != _settings.ModelId ? $" (model: {used})" : "";
            StatusChanged?.Invoke("Ready" + suffix);
        }
        catch (OperationCanceledException)
        {
            bubble.IsStreaming = false;
            bubble.Content = content.Length > 0 ? content.ToString() + "\n\n_(stopped by user)_" : "_(stopped by user)_";
            StatusChanged?.Invoke("Stopped");
        }
        catch (Exception ex)
        {
            bubble.IsStreaming = false;
            var message = _provider.Id == "free"
                ? "The free service is temporarily unavailable or its limit is reached. Try again later, pick another model, or connect your own key: AI → AI Settings."
                : ex.Message;
            bubble.Content = content.Length > 0
                ? content.ToString() + "\n\n⚠ " + message
                : "⚠ " + message;
            StatusChanged?.Invoke("Error");
        }
        finally
        {
            _cts = null;
            _busy = false;
            UpdateBusyUi();
            _history.Add(new ChatMessage("user", userText));
            _history.Add(new ChatMessage("assistant", content.ToString()));
            if (_history.Count > 80) _history.RemoveRange(0, _history.Count - 80);
        }
    }

    private void UpdateBusyUi()
    {
        SendButton.IsEnabled = !_busy;
        StopButton.Visibility = _busy ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ScrollToEnd()
    {
        MessagesScroller.ScrollToEnd();
    }

    private void Stop_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void Insert_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ChatBubble bubble)
        {
            var code = ExtractCode(bubble.Content);
            if (code == null)
            {
                MessageBox.Show("This answer has no code blocks.", "Glow", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            InsertRequested?.Invoke(code);
        }
    }

    private void NewFile_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.DataContext is ChatBubble bubble)
        {
            var code = ExtractCode(bubble.Content) ?? bubble.Content;
            NewFileRequested?.Invoke(code);
        }
    }

    private static string? ExtractCode(string markdown)
    {
        var lines = markdown.Replace("\r\n", "\n").Split('\n');
        var code = new StringBuilder();
        var inFence = false;
        var found = false;
        foreach (var line in lines)
        {
            if (line.TrimStart().StartsWith("```"))
            {
                if (inFence)
                {
                    found = true;
                    break;
                }
                inFence = true;
            }
            else if (inFence)
            {
                code.AppendLine(line);
            }
        }
        if (!found) return null;
        return code.ToString().TrimEnd('\n');
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
}