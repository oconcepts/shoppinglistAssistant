using System.Text.Json;

namespace ShoppingAssistant.Domain.Catalog;

public sealed class Product
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public JsonElement? Images { get; set; }
    public JsonElement? Packaging { get; set; }
}
