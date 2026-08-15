using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using ICSharpCode.AvalonEdit.Highlighting;
using ICSharpCode.AvalonEdit.Highlighting.Xshd;

namespace Glow.Services;

public static class HighlightingService
{
    private static readonly Dictionary<string, string> ExtToResource = new()
    {
        { ".cs", "CSharp.xshd" }, { ".csx", "CSharp.xshd" },
        { ".c", "Cpp.xshd" }, { ".h", "Cpp.xshd" }, { ".cpp", "Cpp.xshd" }, { ".hpp", "Cpp.xshd" },
        { ".cc", "Cpp.xshd" }, { ".cxx", "Cpp.xshd" }, { ".cu", "Cpp.xshd" },
        { ".java", "Java.xshd" },
        { ".js", "JavaScript.xshd" }, { ".mjs", "JavaScript.xshd" }, { ".cjs", "JavaScript.xshd" },
        { ".jsx", "JavaScript.xshd" }, { ".ts", "JavaScript.xshd" }, { ".tsx", "JavaScript.xshd" },
        { ".py", "Python.xshd" }, { ".pyw", "Python.xshd" },
        { ".html", "Html.xshd" }, { ".htm", "Html.xshd" }, { ".shtml", "Html.xshd" },
        { ".xml", "Xml.xshd" }, { ".xaml", "Xml.xshd" }, { ".csproj", "Xml.xshd" },
        { ".props", "Xml.xshd" }, { ".targets", "Xml.xshd" }, { ".config", "Xml.xshd" },
        { ".svg", "Xml.xshd" }, { ".resx", "Xml.xshd" }, { ".plist", "Xml.xshd" },
        { ".css", "Css.xshd" }, { ".scss", "Css.xshd" }, { ".less", "Css.xshd" },
        { ".json", "Json.xshd" }, { ".jsonc", "Json.xshd" }, { ".webmanifest", "Json.xshd" },
        { ".md", "Markdown.xshd" }, { ".markdown", "Markdown.xshd" },
        { ".sql", "Sql.xshd" },
        { ".ps1", "PowerShell.xshd" }, { ".psm1", "PowerShell.xshd" },
        { ".sh", "Bash.xshd" }, { ".bash", "Bash.xshd" }, { ".zsh", "Bash.xshd" },
        { ".go", "Go.xshd" },
        { ".rs", "Rust.xshd" },
        { ".php", "Php.xshd" },
        { ".yml", "Yaml.xshd" }, { ".yaml", "Yaml.xshd" },
        { ".ini", "Ini.xshd" }, { ".cfg", "Ini.xshd" }, { ".properties", "Ini.xshd" }
    };

    private static readonly Dictionary<string, IHighlightingDefinition> DarkCache = new();
    private static readonly Dictionary<string, IHighlightingDefinition> LightCache = new();

    public static bool HasDefinition(string ext) =>
        !string.IsNullOrEmpty(ext) && ExtToResource.ContainsKey(ext.ToLowerInvariant());

    public static IHighlightingDefinition? DefinitionFor(string pathOrExt, bool dark)
    {
        var ext = Path.GetExtension(pathOrExt).ToLowerInvariant();
        if (!ExtToResource.TryGetValue(ext, out var res)) return null;

        var cache = dark ? DarkCache : LightCache;
        if (cache.TryGetValue(ext, out var cached)) return cached;

        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Glow.Highlighting." + res);
        if (stream == null) return null;
        string xshd;
        using (var reader = new StreamReader(stream))
            xshd = reader.ReadToEnd();
        xshd = ApplyPalette(xshd, dark);

        using var stringReader = new StringReader(xshd);
        using var xmlReader = XmlReader.Create(stringReader);
        var definition = HighlightingLoader.Load(xmlReader, HighlightingManager.Instance);
        cache[ext] = definition;
        return definition;
    }

    private static readonly Dictionary<string, string> DarkPalette = new()
    {
        { "{TXT}", "#D4D4D4" }, { "{KEY}", "#C586C0" }, { "{CTRL}", "#C586C0" },
        { "{TYPE}", "#4EC9B0" }, { "{FN}", "#DCDCAA" }, { "{STR}", "#CE9178" },
        { "{ESC}", "#D7BA7D" }, { "{COM}", "#6A9955" }, { "{NUM}", "#B5CEA8" },
        { "{CONST}", "#569CD6" }, { "{PRE}", "#9CDCFE" }, { "{ATTR}", "#D7BA7D" },
        { "{VAR}", "#9CDCFE" }, { "{PROP}", "#9CDCFE" }, { "{TAG}", "#569CD6" },
        { "{ATTRN}", "#9CDCFE" }, { "{OPER}", "#D4D4D4" }, { "{DELIM}", "#D4D4D4" }
    };

    private static readonly Dictionary<string, string> LightPalette = new()
    {
        { "{TXT}", "#1F1F1F" }, { "{KEY}", "#0000FF" }, { "{CTRL}", "#AF00DB" },
        { "{TYPE}", "#267F99" }, { "{FN}", "#795E26" }, { "{STR}", "#A31515" },
        { "{ESC}", "#D16969" }, { "{COM}", "#008000" }, { "{NUM}", "#098658" },
        { "{CONST}", "#0451A5" }, { "{PRE}", "#0000FF" }, { "{ATTR}", "#CD3131" },
        { "{VAR}", "#001080" }, { "{PROP}", "#0070C1" }, { "{TAG}", "#800000" },
        { "{ATTRN}", "#FF0000" }, { "{OPER}", "#1F1F1F" }, { "{DELIM}", "#1F1F1F" }
    };

    private static string ApplyPalette(string xshd, bool dark)
    {
        var palette = dark ? DarkPalette : LightPalette;
        return palette.Aggregate(xshd, (current, kv) => current.Replace(kv.Key, kv.Value));
    }
}