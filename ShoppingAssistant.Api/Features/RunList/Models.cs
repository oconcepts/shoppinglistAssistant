using System.Text.Json.Serialization;
using ShoppingAssistant.Domain.Catalog;

namespace ShoppingAssistant.Features.RunList;

public sealed class RunRequest
{
    public string ListId { get; init; } = "";
    public string Message { get; init; } = "";
}

public sealed class PlannedAction
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = "";

    [JsonPropertyName("query")]
    public string? Query { get; set; }

    [JsonPropertyName("item")]
    public string? Item { get; set; }

    [JsonPropertyName("items")]
    public List<Product>? Items { get; set; }
}

public sealed class PlanResult
{
    [JsonPropertyName("actions")]
    public List<PlannedAction> Actions { get; set; } = [];

    [JsonPropertyName("response")]
    public string? Response { get; set; }

    public PlanResult() { }

    public PlanResult(List<PlannedAction> actions, string? response = null)
    {
        Actions = actions;
        Response = response;
    }
}

public sealed record ActionOutcome(
    [property: JsonPropertyName("action")] string Action,
    [property: JsonPropertyName("ok")] bool Ok,
    [property: JsonPropertyName("error")] string? Error,
    [property: JsonPropertyName("link")] string? Link,
    [property: JsonPropertyName("productTitle")] string? ProductTitle = null);

public sealed record RunResponse(
    [property: JsonPropertyName("listId")] string ListId,
    [property: JsonPropertyName("message")] string Message,
    [property: JsonPropertyName("response")] string Response,
    [property: JsonPropertyName("outcomes")] IReadOnlyList<ActionOutcome> Outcomes);

public sealed class ProductValidationResult
{
    [JsonPropertyName("shouldAdd")]
    public bool ShouldAdd { get; set; }

    [JsonPropertyName("alreadyInList")]
    public bool AlreadyInList { get; set; }

    [JsonPropertyName("productId")]
    public string? ProductId { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

