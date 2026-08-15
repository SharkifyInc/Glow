using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Glow.Controls;
using Glow.Services;
using Glow.Windows;
using Microsoft.Win32;

namespace Glow;

public partial class MainWindow : Window
{
    public static readonly RoutedCommand ToggleChatCommand = new("ToggleChat", typeof(MainWindow));

    private Settings _settings;
    private FileTree _fileTree = null!;
    private ChatPanel _chatPanel = null!;
    private int _untitledCounter = 1;

    public MainWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        Title = "Glow — AI IDE";

        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (_, _) => SaveActive(false)));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Open, (_, _) => OpenFileDialog()));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.New, (_, _) => NewFile()));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Close, (_, _) => CloseActiveTab()));
        CommandBindings.Add(new CommandBinding(ToggleChatCommand, (_, _) => ToggleChat()));

        _fileTree = new FileTree();
        _fileTree.FileOpenRequested += OpenFile;
        TreeHost.Content = _fileTree;

        _chatPanel = new ChatPanel(_settings);
        _chatPanel.InsertRequested += InsertCode;
        _chatPanel.NewFileRequested += CreateFileFromContent;
        _chatPanel.SettingsRequested += OpenSettings;
        _chatPanel.StatusChanged += s => StatusAi.Text = s;
        _chatPanel.FileContextProvider = GetActiveFileContext;
        ChatHost.Content = _chatPanel;

        Tabs.SelectionChanged += (_, _) => UpdateStatus();

        if (_settings.LastFolder.Length > 0 && System.IO.Directory.Exists(_settings.LastFolder))
            LoadFolder(_settings.LastFolder);

        ApplyThemeToEditors();
        UpdateStatus();
    }

    private void LoadFolder(string path)
    {
        _settings.LastFolder = path;
        SettingsService.Save(_settings);
        _fileTree.LoadFolder(path);
        FolderLabel.Text = path;
        FolderLabel.ToolTip = path;
    }

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Open project folder" };
        if (dlg.ShowDialog(this) == true)
            LoadFolder(dlg.FolderName);
    }

    private void OpenFileDialog()
    {
        var dlg = new OpenFileDialog { Title = "Open File", Filter = "All files (*.*)|*.*" };
        if (dlg.ShowDialog(this) == true)
            OpenFile(dlg.FileName);
    }

    private void OpenFile(string path)
    {
        foreach (var tab in Tabs.Items.OfType<TabItem>())
        {
            if (tab.Tag is EditorPane existing && existing.FilePath == path)
            {
                Tabs.SelectedItem = tab;
                return;
            }
        }
        var pane = new EditorPane();
        try
        {
            pane.OpenFile(path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not open file:\n" + ex.Message, "Glow", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }
        AddTab(pane);
    }

    private void AddTab(EditorPane pane)
    {
        var tab = new TabItem { Tag = pane };
        var header = new StackPanel { Orientation = Orientation.Horizontal };
        var titleText = new TextBlock
        {
            Text = pane.TabTitle,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 10, 0),
            MaxWidth = 220,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        var close = new Button
        {
            Content = "\u2715",
            Style = (Style)FindResource("TabCloseButton"),
            VerticalAlignment = VerticalAlignment.Center,
            ToolTip = "Close"
        };
        close.Click += (_, _) => CloseTab(tab);
        header.Children.Add(titleText);
        header.Children.Add(close);
        tab.Header = header;

        var menu = new ContextMenu();
        var closeItem = new MenuItem { Header = "Close" };
        closeItem.Click += (_, _) => CloseTab(tab);
        var closeAll = new MenuItem { Header = "Close All" };
        closeAll.Click += (_, _) =>
        {
            while (Tabs.Items.Count > 0) CloseTab((TabItem)Tabs.Items[0]);
        };
        menu.Items.Add(closeItem);
        menu.Items.Add(closeAll);
        tab.ContextMenu = menu;
        tab.Content = pane;

        pane.TitleChanged += p =>
        {
            if (p == tab.Tag)
                titleText.Text = p.TabTitle + (p.IsDirty ? " ●" : "");
        };
        pane.CaretInfoChanged += (_, info) => StatusCaret.Text = info;

        Tabs.Items.Add(tab);
        Tabs.SelectedItem = tab;
        UpdateStatus();
    }

    private EditorPane? ActivePane => (Tabs.SelectedItem as TabItem)?.Tag as EditorPane;

    private void NewFile()
    {
        var pane = new EditorPane();
        pane.NewDocument("Untitled-" + _untitledCounter++);
        AddTab(pane);
    }

    private void SaveActive(bool saveAs)
    {
        var pane = ActivePane;
        if (pane == null) return;
        if (saveAs || pane.FilePath.Length == 0)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Save File",
                Filter = "All files (*.*)|*.*",
                FileName = pane.TabTitle
            };
            if (dlg.ShowDialog(this) != true) return;
            pane.SaveAs(dlg.FileName);
        }
        else
        {
            try
            {
                pane.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not save:\n" + ex.Message, "Glow", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        UpdateStatus();
    }

    private void Save_Click(object sender, RoutedEventArgs e) => SaveActive(false);
    private void SaveAs_Click(object sender, RoutedEventArgs e) => SaveActive(true);
    private void NewFile_Click(object sender, RoutedEventArgs e) => NewFile();
    private void OpenFile_Click(object sender, RoutedEventArgs e) => OpenFileDialog();

    private void CloseActiveTab()
    {
        if (Tabs.SelectedItem is TabItem tab) CloseTab(tab);
    }

    private void CloseTab_Click(object sender, RoutedEventArgs e) => CloseActiveTab();

    private void CloseTab(TabItem tab)
    {
        if (tab.Tag is EditorPane pane && pane.IsDirty)
        {
            var r = MessageBox.Show(this,
                "File \"" + pane.TabTitle + "\" has unsaved changes. Save?",
                "Glow", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
            if (r == MessageBoxResult.Cancel) return;
            if (r == MessageBoxResult.Yes)
            {
                SaveActive(false);
                if (pane.IsDirty) return;
            }
        }
        Tabs.Items.Remove(tab);
        UpdateStatus();
    }

    private void ToggleChat()
    {
        ChatSide.Visibility = ChatSide.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        var visible = ChatSide.Visibility == Visibility.Visible;
        ActivityChat.IsChecked = visible;
        MenuAiPanel.IsChecked = visible;
    }

    private void ToggleChat_Click(object sender, RoutedEventArgs e) => ToggleChat();

    private void ToggleTree()
    {
        TreeSide.Visibility = TreeSide.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        var visible = TreeSide.Visibility == Visibility.Visible;
        ActivityExplorer.IsChecked = visible;
        MenuFilesPanel.IsChecked = visible;
    }

    private void ToggleTree_Click(object sender, RoutedEventArgs e) => ToggleTree();

    private void ActivityExplorer_Click(object sender, RoutedEventArgs e) => ToggleTree();

    private void ActivityChat_Click(object sender, RoutedEventArgs e) => ToggleChat();

    private void RefreshTree_Click(object sender, RoutedEventArgs e) => _fileTree.Refresh();

    private void InsertCode(string code)
    {
        var pane = ActivePane;
        if (pane == null)
        {
            NewFile();
            pane = ActivePane;
        }
        if (pane == null) return;
        pane.Text.SelectedText = code;
        pane.Text.Focus();
        pane.MarkDirtyFromOutside();
    }

    private void CreateFileFromContent(string content)
    {
        var dlg = new SaveFileDialog { Title = "Save Created File", Filter = "All files (*.*)|*.*" };
        if (dlg.ShowDialog(this) != true) return;
        try
        {
            var pane = new EditorPane();
            pane.NewDocument(System.IO.Path.GetFileName(dlg.FileName));
            pane.Text.Text = content;
            pane.SaveAs(dlg.FileName);
            AddTab(pane);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "Could not create file:\n" + ex.Message, "Glow", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? GetActiveFileContext()
    {
        var pane = ActivePane;
        if (pane == null) return null;
        var name = pane.FilePath.Length > 0 ? pane.FilePath : pane.TabTitle;
        var ext = System.IO.Path.GetExtension(name).TrimStart('.');
        return "Open file: " + name + "\n```" + ext + "\n" + pane.Text.Text + "\n```";
    }

    private void UpdateStatus()
    {
        var pane = ActivePane;
        StatusPath.Text = pane == null ? "No open files" : (pane.FilePath.Length > 0 ? pane.FilePath : pane.TabTitle + " (unsaved)");
        if (pane == null) StatusCaret.Text = "";
        if (_chatPanel != null)
            StatusModel.Text = "Model: " + _settings.ModelId;
    }

    private void OpenSettings()
    {
        var win = new SettingsWindow(_settings) { Owner = this };
        win.ShowDialog();
        _settings = SettingsService.Load();
        _chatPanel.UpdateSettings(_settings);
        ApplyThemeToEditors();
        UpdateStatus();
    }

    private void Settings_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private void ApplyThemeToEditors()
    {
        foreach (var tab in Tabs.Items.OfType<TabItem>())
            if (tab.Tag is EditorPane pane) pane.ApplyTheme();
        ThemeService.Apply(_settings.Theme);
    }

    private void About_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "Glow — AI code editor for Windows\n\n" +
            "• AI models out of the box — no key required\n" +
            "• BYOK: your own key for OpenAI, Claude, Gemini, DeepSeek, OpenRouter, Groq\n" +
            "• Keys are stored in Windows Credential Manager",
            "About Glow", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    private async void AiExplainFile_Click(object sender, RoutedEventArgs e)
    {
        var pane = ActivePane;
        if (pane == null) return;
        await _chatPanel.RunAiActionAsync(
            "You are an AI assistant inside a code editor. Explain the following code clearly, step by step.",
            pane.Text.Text);
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        foreach (var tab in Tabs.Items.OfType<TabItem>().ToList())
        {
            if (tab.Tag is EditorPane pane && pane.IsDirty)
            {
                Tabs.SelectedItem = tab;
                var r = MessageBox.Show(this,
                    "File \"" + pane.TabTitle + "\" has unsaved changes. Save before exit?",
                    "Glow", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (r == MessageBoxResult.Cancel) { e.Cancel = true; return; }
                if (r == MessageBoxResult.Yes)
                {
                    SaveActive(false);
                    if (pane.IsDirty) { e.Cancel = true; return; }
                }
            }
        }
        base.OnClosing(e);
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Application.Current.Shutdown();
    }
}