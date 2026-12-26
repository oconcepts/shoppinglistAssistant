using System.Text.Json;
using System.Text.Json.Serialization;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Features.RunList;

namespace ShoppingAssistant.Infrastructure.Search;

public sealed class SearchApiClient : ISearchApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;

    public SearchApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            "/products/search?q=" + Uri.EscapeDataString(query),
            cancellationToken);
        if (!response.IsSuccessStatusCode)
            return [];

        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("products", out var products) ||
            products.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var results = new List<Product>();
        foreach (var product in products.EnumerateArray())
        {
            var searchProduct = product.Deserialize<SearchProductResponse>(JsonOptions);
            if (searchProduct is not null && !string.IsNullOrWhiteSpace(searchProduct.Title))
            {
                results.Add(new Product
                {
                    Id = searchProduct.Id,
                    Title = searchProduct.Title,
                    Images = searchProduct.Images,
                    Packaging = searchProduct.Packaging
                });
            }
        }

        return results;
    }

    private sealed class SearchProductResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("title")]
        public string Title { get; set; } = "";

        [JsonPropertyName("images")]
        public JsonElement? Images { get; set; }

        [JsonPropertyName("packaging")]
        public JsonElement? Packaging { get; set; }
    }
}
