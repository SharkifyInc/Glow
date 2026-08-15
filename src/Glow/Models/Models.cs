using System.Collections.Generic;

namespace Glow.Models;

public sealed class ModelPreset
{
    public string Id { get; set; } = "";
    public string Display { get; set; } = "";
}

public sealed class ProviderPreset
{
    public string Id { get; set; } = "";
    public string Display { get; set; } = "";
    public string BaseUrl { get; set; } = "";
    public string ChatPath { get; set; } = "/chat/completions";
    public bool RequiresKey { get; set; }
    public string Description { get; set; } = "";
    public List<ModelPreset> Models { get; set; } = new();
    public bool IsCustom { get; set; }
    public string KeyTarget => "Glow:ApiKey:" + Id;
}

public sealed class ChatMessage
{
    public string Role { get; set; }
    public string Content { get; set; }

    public ChatMessage(string role, string content)
    {
        Role = role;
        Content = content;
    }
}