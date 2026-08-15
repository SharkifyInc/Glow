# Glow — AI IDE for Windows

A native Windows IDE (C# / WPF, not Electron). Editor powered by AvalonEdit.
Ships as a single `Glow.exe` — no dependencies, no installation required.

## Features

- **AI models out of the box** — the built-in free provider works right after launch, no key, no sign-up
- **BYOK** — bring your own key for OpenAI, Anthropic (Claude), Google Gemini, DeepSeek, Groq, OpenRouter, or any OpenAI-compatible server
- Keys are stored in the **Windows Credential Manager**, never in files
- Code editor: syntax highlighting for dozens of languages, tabs, file tree, Ctrl+F search, open/save
- AI panel on the right: streaming chat, insert code into file, create a new file
- AI actions on selected code (right-click): explain, fix errors, optimize, add comments
- Dark and light themes (chosen on first launch, changeable in settings)

## First launch

1. Run `Glow.exe`
2. The setup wizard: pick a theme → pick an AI source
   - **Free** — built-in models, no key required
   - **BYOK** — paste an API key (you can also do it later in AI → AI Settings)
3. Open a folder (File → Open Folder) and start coding with AI

The wizard only runs once — your settings are saved, next launch opens the IDE directly.

## Build

Requires .NET SDK 8 (Windows):

```powershell
powershell -ExecutionPolicy Bypass -File publish.ps1
```

Result: `dist\Glow.exe` (single-file, self-contained, ~155 MB).

## Honest note about the free provider

The free provider is a public community cloud service.
It works "as is": in good periods it answers quickly, in bad periods it may return a limit.
Automatic retries and a fallback are built in. For fast, stable work
BYOK is recommended (e.g. OpenRouter — one key to hundreds of models).

## Project structure

```
src/Glow/
  App.xaml(.cs)                — startup: theme, wizard or main window
  MainWindow.xaml(.cs)         — main IDE window
  Windows/
    FirstRunWindow             — first-run wizard (theme + provider)
    SettingsWindow             — AI settings (BYOK, models, theme)
  Controls/
    EditorPane                 — AvalonEdit editor + AI actions
    FileTree                   — folder tree
    ChatPanel                  — AI panel (chat, streaming, insert code)
  Services/
    ProviderRegistry           — providers and built-in models
    AiClient                   — OpenAI-compatible client (SSE + retry)
    SettingsService            — config in %AppData%\Glow
    CredentialManager          — API keys in Windows Credential Manager
    ThemeService               — theme switching
  Themes/                      — Dark.xaml, Light.xaml
```

## Hotkeys

| Key | Action |
|---|---|
| Ctrl+S | Save |
| Ctrl+O | Open file |
| Ctrl+N | New file |
| Ctrl+W | Close tab |
| Ctrl+B | Toggle AI panel |
| Ctrl+F | Find in file |
| Ctrl+Enter | Send message to AI |