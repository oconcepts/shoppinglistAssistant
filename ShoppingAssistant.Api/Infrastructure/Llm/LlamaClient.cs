using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ShoppingAssistant.Features.RunList;
using ShoppingAssistant.Infrastructure.Configuration;

namespace ShoppingAssistant.Infrastructure.Llm;

public sealed class LlamaClient : ILlmClient
{
    private readonly HttpClient _httpClient;
    private readonly LlamaOptions _options;

    public LlamaClient(HttpClient httpClient, IOptions<LlamaOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<string> ChatAsync(string systemPrompt, string userPrompt, double temperature, CancellationToken cancellationToken)
    {
        var payload = new
        {
            model = _options.Model,
            temperature,
            max_tokens = 128,
            chat_template_kwargs = new { enable_thinking = false },
            messages = new[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var response = await _httpClient.PostAsJsonAsync("/v1/chat/completions", payload, cancellationToken);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        var root = document.RootElement;
        if (root.TryGetProperty("choices", out var choices) &&
            choices.ValueKind == JsonValueKind.Array &&
            choices.GetArrayLength() > 0)
        {
            var choice = choices[0];
            if (choice.TryGetProperty("message", out var message) &&
                message.TryGetProperty("content", out var content))
            {
                return content.GetString() ?? "";
            }
        }

        return "";
    }
}
