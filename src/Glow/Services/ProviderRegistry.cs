using System.Collections.Generic;
using Glow.Models;

namespace Glow.Services;

public static class ProviderRegistry
{
    public static List<ProviderPreset> Providers { get; } = Build();

    public static ProviderPreset Get(string id) =>
        Providers.Find(p => p.Id == id) ?? Providers[0];

    public static ProviderPreset GetCustom(string baseUrl, string model)
    {
        var p = new ProviderPreset
        {
            Id = "custom",
            Display = "Custom server (OpenAI-compatible)",
            BaseUrl = baseUrl,
            RequiresKey = false,
            IsCustom = true,
            Description = "Any OpenAI-compatible endpoint: llama.cpp, vLLM, LM Studio and more.",
            Models = new List<ModelPreset> { new ModelPreset { Id = model, Display = model } }
        };
        return p;
    }

    private static List<ProviderPreset> Build()
    {
        var list = new List<ProviderPreset>
        {
            new ProviderPreset
            {
                Id = "free",
                Display = "Free — built-in models, no key needed",
                BaseUrl = "https://api.llm7.io/v1",
                RequiresKey = false,
                Description = "Free cloud models that work right after install. No key needed, nothing is downloaded to your PC.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "codestral-latest", Display = "Codestral (code)" },
                    new ModelPreset { Id = "DeepSeek-V4-Flash-0731", Display = "DeepSeek V4 Flash" },
                    new ModelPreset { Id = "gpt-oss:20b", Display = "GPT-OSS 20B" },
                    new ModelPreset { Id = "mistral-Nemo-Instruct-2407", Display = "Mistral Nemo" }
                }
            },
            new ProviderPreset
            {
                Id = "openrouter",
                Display = "OpenRouter (BYOK)",
                BaseUrl = "https://openrouter.ai/api/v1",
                RequiresKey = true,
                Description = "One key — hundreds of models: GPT, Claude, Gemini, Llama, DeepSeek and more.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "openai/gpt-4o", Display = "GPT-4o" },
                    new ModelPreset { Id = "openai/gpt-4o-mini", Display = "GPT-4o mini" },
                    new ModelPreset { Id = "openai/o3-mini", Display = "o3-mini" },
                    new ModelPreset { Id = "anthropic/claude-sonnet-4", Display = "Claude Sonnet 4" },
                    new ModelPreset { Id = "anthropic/claude-opus-4", Display = "Claude Opus 4" },
                    new ModelPreset { Id = "google/gemini-2.5-pro", Display = "Gemini 2.5 Pro" },
                    new ModelPreset { Id = "google/gemini-2.5-flash", Display = "Gemini 2.5 Flash" },
                    new ModelPreset { Id = "deepseek/deepseek-chat", Display = "DeepSeek V3" },
                    new ModelPreset { Id = "deepseek/deepseek-r1", Display = "DeepSeek R1" },
                    new ModelPreset { Id = "meta-llama/llama-3.3-70b-instruct", Display = "Llama 3.3 70B" }
                }
            },
            new ProviderPreset
            {
                Id = "openai",
                Display = "OpenAI (BYOK)",
                BaseUrl = "https://api.openai.com/v1",
                RequiresKey = true,
                Description = "Official OpenAI API: GPT-4o, o3, o4-mini.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "gpt-4o", Display = "GPT-4o" },
                    new ModelPreset { Id = "gpt-4o-mini", Display = "GPT-4o mini" },
                    new ModelPreset { Id = "gpt-4.1", Display = "GPT-4.1" },
                    new ModelPreset { Id = "o3-mini", Display = "o3-mini" },
                    new ModelPreset { Id = "o4-mini", Display = "o4-mini" }
                }
            },
            new ProviderPreset
            {
                Id = "anthropic",
                Display = "Anthropic — Claude (BYOK)",
                BaseUrl = "https://api.anthropic.com/v1",
                RequiresKey = true,
                Description = "Official Anthropic API: Claude Sonnet, Opus, Haiku.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "claude-sonnet-4", Display = "Claude Sonnet 4" },
                    new ModelPreset { Id = "claude-opus-4", Display = "Claude Opus 4" },
                    new ModelPreset { Id = "claude-haiku-4-5", Display = "Claude Haiku 4.5" }
                }
            },
            new ProviderPreset
            {
                Id = "gemini",
                Display = "Google Gemini (BYOK)",
                BaseUrl = "https://generativelanguage.googleapis.com/v1beta/openai",
                RequiresKey = true,
                Description = "Official Google API: Gemini 2.0/2.5, key from ai.google.dev.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "gemini-2.5-pro", Display = "Gemini 2.5 Pro" },
                    new ModelPreset { Id = "gemini-2.5-flash", Display = "Gemini 2.5 Flash" },
                    new ModelPreset { Id = "gemini-2.0-flash", Display = "Gemini 2.0 Flash" }
                }
            },
            new ProviderPreset
            {
                Id = "deepseek",
                Display = "DeepSeek (BYOK)",
                BaseUrl = "https://api.deepseek.com/v1",
                RequiresKey = true,
                Description = "Cheap and powerful DeepSeek V3 / R1, key from platform.deepseek.com.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "deepseek-chat", Display = "DeepSeek V3 (chat)" },
                    new ModelPreset { Id = "deepseek-reasoner", Display = "DeepSeek R1 (reasoner)" }
                }
            },
            new ProviderPreset
            {
                Id = "groq",
                Display = "Groq (BYOK)",
                BaseUrl = "https://api.groq.com/openai/v1",
                RequiresKey = true,
                Description = "Very fast open models: Llama, Mixtral. Has a free tier.",
                Models = new List<ModelPreset>
                {
                    new ModelPreset { Id = "llama-3.3-70b-versatile", Display = "Llama 3.3 70B" },
                    new ModelPreset { Id = "llama-3.1-8b-instant", Display = "Llama 3.1 8B" },
                    new ModelPreset { Id = "mixtral-8x7b-32768", Display = "Mixtral 8x7B" }
                }
            }
        };
        return list;
    }
}