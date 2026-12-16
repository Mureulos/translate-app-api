using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using translate_app.Domain.Services;

namespace translate_app.Infrastructure.Services;

/// <summary>
/// Calls any OpenAI-compatible Chat Completions API (Google Gemini, Groq, OpenRouter...).
/// Used in production, where running Ollama for free is not possible.
/// </summary>
public sealed class OpenAICompatibleAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly string _model;

    public OpenAICompatibleAIService(HttpClient httpClient, IConfiguration configuration)
    {
        var baseUrl = configuration["AI:BaseUrl"]
            ?? throw new InvalidOperationException("AI:BaseUrl not configured!");
        var apiKey = configuration["AI:ApiKey"]
            ?? throw new InvalidOperationException("AI:ApiKey not configured!");
        _model = configuration["AI:Model"]
            ?? throw new InvalidOperationException("AI:Model not configured!");

        _httpClient = httpClient;
        _httpClient.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
    }

    public async Task<string> TranslateAsync(
        string text,
        string targetLanguage,
        string? sourceLanguage = null,
        CancellationToken cancellationToken = default,
        string? contextTag = null)
    {
        var prompt = TranslationPrompt.Build(text, targetLanguage, sourceLanguage, contextTag);

        var request = new ChatRequest(
            _model,
            [new ChatMessage("user", prompt)],
            Temperature: 0.2);

        // Buffered body (with Content-Length) instead of chunked, which some providers reject.
        using var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
        using var response = await _httpClient.PostAsync("chat/completions", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"AI provider returned {(int)response.StatusCode}: {body}",
                null,
                response.StatusCode);
        }

        var result = await response.Content.ReadFromJsonAsync<ChatResponse>(cancellationToken);
        var translated = result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;

        return TranslationPrompt.CleanResponse(translated);
    }

    private sealed record ChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] ChatMessage[] Messages,
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record ChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string? Content);

    private sealed record ChatChoice(
        [property: JsonPropertyName("message")] ChatMessage? Message);

    private sealed record ChatResponse(
        [property: JsonPropertyName("choices")] ChatChoice[]? Choices);
}
