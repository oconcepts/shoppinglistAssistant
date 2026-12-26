using System.Net.Http.Json;
using System.Text.Json;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Features.RunList;

namespace ShoppingAssistant.Infrastructure.ShoppingLists;

public sealed class ShoppingListApiClient : IShoppingListApiClient
{
    private readonly HttpClient _httpClient;

    public ShoppingListApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IReadOnlyList<Product>> GetItemsAsync(string listId, CancellationToken cancellationToken)
    {
        using var response = await _httpClient.GetAsync(
            "/lists/" + Uri.EscapeDataString(listId),
            cancellationToken);
        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(cancellationToken));
        if (!document.RootElement.TryGetProperty("items", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var products = new List<Product>();
        foreach (var item in items.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var value = item.GetString();
                if (!string.IsNullOrWhiteSpace(value))
                    products.Add(new Product { Title = value });
            }
            else if (item.ValueKind == JsonValueKind.Object)
            {
                var title = ReadString(item, "title") ?? ReadString(item, "name");
                if (!string.IsNullOrWhiteSpace(title))
                {
                    products.Add(new Product
                    {
                        Id = ReadString(item, "id") ?? "",
                        Title = title,
                        Images = ReadElement(item, "images"),
                        Packaging = ReadElement(item, "packaging")
                    });
                }
            }
        }

        return products;
    }

    public async Task<bool> AddItemAsync(
        string listId,
        IReadOnlyCollection<Product> items,
        CancellationToken cancellationToken)
    {
        using var response = await _httpClient.PatchAsJsonAsync(
            "/lists/" + Uri.EscapeDataString(listId),
            new { items },
            cancellationToken);
        return response.IsSuccessStatusCode;
    }

    private static string? ReadString(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property) &&
               property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;
    }

    private static JsonElement? ReadElement(JsonElement element, string propertyName)
    {
        return element.TryGetProperty(propertyName, out var property)
            ? property.Clone()
            : null;
    }
}
