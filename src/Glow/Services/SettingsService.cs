using System;
using System.IO;
using System.Text.Json;

namespace Glow.Services;

public sealed class Settings
{
    public bool FirstRunDone { get; set; }
    public string Theme { get; set; } = "Dark";
    public string ProviderId { get; set; } = "free";
    public string ModelId { get; set; } = "openai";
    public string CustomBaseUrl { get; set; } = "";
    public string CustomModel { get; set; } = "";
    public string LastFolder { get; set; } = "";
}

public static class SettingsService
{
    private static string Dir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Glow");

    private static string PathFile => Path.Combine(Dir, "config.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(PathFile))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(PathFile)) ?? new Settings();
        }
        catch
        {
        }
        return new Settings();
    }

    public static void Save(Settings s)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllText(PathFile, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
        }
    }

    public static string? GetKey(string providerId) => CredentialManager.Read("Glow:ApiKey:" + providerId);

    public static void SetKey(string providerId, string? key) => CredentialManager.Write("Glow:ApiKey:" + providerId, key ?? "");
}