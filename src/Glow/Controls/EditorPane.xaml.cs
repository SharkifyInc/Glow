using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using ICSharpCode.AvalonEdit;
using ICSharpCode.AvalonEdit.Search;
using Glow.Services;

namespace Glow.Controls;

public partial class EditorPane : UserControl
{
    public event Action<EditorPane, string, string>? AiActionRequested;
    public event Action<EditorPane>? TitleChanged;
    public event Action<EditorPane, string>? CaretInfoChanged;

    public string FilePath { get; private set; } = "";
    public bool IsDirty { get; private set; }
    public TextEditor Text => Editor;

    public EditorPane()
    {
        InitializeComponent();
        Editor.TextChanged += (_, _) =>
        {
            if (!IsDirty && FilePath.Length > 0)
            {
                IsDirty = true;
                TitleChanged?.Invoke(this);
            }
        };
        Editor.TextArea.Caret.PositionChanged += (_, _) =>
        {
            var p = Editor.TextArea.Caret.Position;
            CaretInfoChanged?.Invoke(this, $"Line {p.Line}, column {p.Column}");
        };
        SearchPanel.Install(Editor);
        ApplyTheme();
    }

    public static string TitleFor(string path) => Path.GetFileName(path);

    public void OpenFile(string path)
    {
        var info = new FileInfo(path);
        if (info.Length > 30 * 1024 * 1024)
            throw new IOException("File is too large to open in the editor (max 30 MB).");
        if (LooksBinary(path))
            throw new IOException("This looks like a binary file and cannot be opened in the text editor.");

        FilePath = path;
        Editor.Load(path);
        IsDirty = false;
        ApplyHighlighting(path);
        Editor.ScrollToHome();
    }

    private static bool LooksBinary(string path)
    {
        if (new[] { ".png", ".jpg", ".jpeg", ".gif", ".bmp", ".ico", ".exe", ".dll", ".zip", ".7z", ".rar",
                    ".pdf", ".mp3", ".mp4", ".wav", ".avi", ".mkv", ".woff", ".woff2", ".ttf", ".otf",
                    ".bin", ".dat", ".db", ".sqlite", ".sqlite3", ".jar", ".class", ".o", ".obj", ".pyc",
                    ".iso", ".cab", ".msi", ".pak", ".pack", ".unity3d", ".wasm", ".webp", ".avif" }
                .Contains(Path.GetExtension(path).ToLowerInvariant()))
            return true;

        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            var buf = new byte[8192];
            var read = fs.Read(buf, 0, buf.Length);
            for (var i = 0; i < read; i++)
                if (buf[i] == 0)
                    return true;
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
        return false;
    }

    public void NewDocument(string title)
    {
        FilePath = "";
        Editor.Text = "";
        IsDirty = false;
        Editor.SyntaxHighlighting = null;
        _untitledTitle = title;
    }

    private string _untitledTitle = "Untitled";

    public string TabTitle
    {
        get
        {
            if (FilePath.Length > 0) return TitleFor(FilePath);
            return _untitledTitle;
        }
    }

    public void Save()
    {
        if (FilePath.Length == 0) return;
        WriteFile(FilePath, Editor.Text);
        IsDirty = false;
        TitleChanged?.Invoke(this);
    }

    public void SaveAs(string path)
    {
        FilePath = path;
        WriteFile(path, Editor.Text);
        IsDirty = false;
        ApplyHighlighting(path);
        TitleChanged?.Invoke(this);
    }

    public void MarkDirtyFromOutside()
    {
        IsDirty = true;
        TitleChanged?.Invoke(this);
    }

    private static void WriteFile(string path, string text)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        writer.Write(text);
    }

    private void ApplyHighlighting(string path)
    {
        Editor.SyntaxHighlighting = HighlightingService.DefinitionFor(path, ThemeService.IsDark);
    }

    public void ApplyTheme()
    {
        Editor.Background = ThemeService.Brush("EditorBackground");
        Editor.Foreground = ThemeService.Brush("EditorForeground");
        Editor.LineNumbersForeground = ThemeService.Brush("LineNumbersBrush");
        Editor.TextArea.TextView.LinkTextForegroundBrush = ThemeService.Brush("Accent");
        Editor.TextArea.SelectionBrush = ThemeService.Brush("SelectionBrush");
        Editor.TextArea.SelectionBorder = null;
        if (FilePath.Length > 0)
            ApplyHighlighting(FilePath);
    }

    private void AiAction(string systemPrompt)
    {
        var code = Editor.SelectedText;
        if (string.IsNullOrWhiteSpace(code))
            code = Editor.Text;
        if (string.IsNullOrWhiteSpace(code)) return;
        AiActionRequested?.Invoke(this, systemPrompt, code);
    }

    private void Explain_Click(object sender, RoutedEventArgs e) =>
        AiAction("You are an AI assistant inside a code editor. Explain the following code clearly, step by step. Answer with text only, no extra words.");

    private void Fix_Click(object sender, RoutedEventArgs e) =>
        AiAction("You are an AI assistant inside a code editor. Find and fix errors in the following code. Return the full fixed code in a code block and briefly list what was fixed.");

    private void Optimize_Click(object sender, RoutedEventArgs e) =>
        AiAction("You are an AI assistant inside a code editor. Optimize the following code for performance and readability. Return the full improved code in a code block and briefly describe the changes.");

    private void Comment_Click(object sender, RoutedEventArgs e) =>
        AiAction("You are an AI assistant inside a code editor. Add clear comments to the following code. Return the whole code with comments in a code block.");

    private void Cut_Click(object sender, RoutedEventArgs e) => Editor.Cut();
    private void Copy_Click(object sender, RoutedEventArgs e) => Editor.Copy();
    private void Paste_Click(object sender, RoutedEventArgs e) => Editor.Paste();
    private void SelectAll_Click(object sender, RoutedEventArgs e) => Editor.SelectAll();
}