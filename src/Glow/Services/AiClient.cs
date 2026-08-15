using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Glow.Models;

namespace Glow.Services;

public sealed class AiClient
{
    private readonly HttpClient _http;

    public AiClient()
    {
        _http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
    }

    public async Task<string> StreamChatAsync(
        string endpoint,
        IReadOnlyList<string> models,
        string? apiKey,
        IReadOnlyList<ChatMessage> messages,
        Action<string> onContent,
        Action<string>? onReasoning,
        Action<string>? onModel,
        CancellationToken ct)
    {
        Exception? last = null;
        for (var i = 0; i < models.Count; i++)
        {
            var model = models[i];
            var isLast = i == models.Count - 1;
            for (var attempt = 1; attempt <= 2; attempt++)
            {
                try
                {
                    await SendAsync(endpoint, model, apiKey, messages, true, onContent, onReasoning, onModel, ct);
                    return model;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (HttpRequestException ex)
                {
                    last = ex;
                    await Task.Delay(attempt * 1200, ct);
                }
            }
            if (!isLast) continue;
            try
            {
                await SendAsync(endpoint, model, apiKey, messages, false, onContent, onReasoning, onModel, ct);
                return model;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (HttpRequestException ex)
            {
                last = ex;
            }
        }

        throw last ?? new HttpRequestException("All request attempts failed.");
    }

    private async Task SendAsync(
        string endpoint,
        string model,
        string? apiKey,
        IReadOnlyList<ChatMessage> messages,
        bool stream,
        Action<string> onContent,
        Action<string>? onReasoning,
        Action<string>? onModel,
        CancellationToken ct)
    {
        var payload = new
        {
            model,
            stream,
            messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray()
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json")
        };
        if (!string.IsNullOrEmpty(apiKey))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync(ct);
            throw new HttpRequestException($"API returned error {(int)response.StatusCode}: {Truncate(err, 300)}");
        }

        if (stream)
        {
            await ReadStreamAsync(response, onContent, onReasoning, onModel, ct);
        }
        else
        {
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var root = doc.RootElement;
            if (root.TryGetProperty("choices", out var choices) && choices.GetArrayLength() > 0)
            {
                var message = choices[0].GetProperty("message");
                if (message.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String)
                    onContent(c.GetString() ?? "");
                if (onReasoning != null)
                {
                    if (message.TryGetProperty("reasoning", out var r) && r.ValueKind == JsonValueKind.String)
                        onReasoning(r.GetString() ?? "");
                    if (message.TryGetProperty("reasoning_content", out var rc) && rc.ValueKind == JsonValueKind.String)
                        onReasoning(rc.GetString() ?? "");
                }
            }
            if (onModel != null && root.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String)
                onModel(m.GetString() ?? "");
        }
    }

    private static async Task ReadStreamAsync(
        HttpResponseMessage response,
        Action<string> onContent,
        Action<string>? onReasoning,
        Action<string>? onModel,
        CancellationToken ct)
    {
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        string? line;
        while ((line = await reader.ReadLineAsync(ct)) != null)
        {
            if (string.IsNullOrWhiteSpace(line) || !line.StartsWith("data:")) continue;
            var payloadLine = line["data:".Length..].Trim();
            if (payloadLine == "[DONE]") break;
            if (!payloadLine.StartsWith("{")) continue;

            try
            {
                using var doc = JsonDocument.Parse(payloadLine);
                var root = doc.RootElement;
                if (!root.TryGetProperty("choices", out var choices) || choices.GetArrayLength() == 0) continue;
                var delta = choices[0].GetProperty("delta");

                if (delta.TryGetProperty("content", out var c) && c.ValueKind == JsonValueKind.String)
                    onContent(c.GetString() ?? "");
                if (onReasoning != null)
                {
                    if (delta.TryGetProperty("reasoning", out var r) && r.ValueKind == JsonValueKind.String)
                        onReasoning(r.GetString() ?? "");
                    if (delta.TryGetProperty("reasoning_content", out var rc) && rc.ValueKind == JsonValueKind.String)
                        onReasoning(rc.GetString() ?? "");
                }
                if (onModel != null && delta.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String)
                    onModel(m.GetString() ?? "");
            }
            catch (JsonException)
            {
            }
        }
    }

    private static string Truncate(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}