namespace ShoppingAssistant.Infrastructure.Configuration;

public sealed class LlamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:8080";
    public string Model { get; set; } = "qwen3.5";
}

public sealed class ApiOptions
{
    public string SearchBaseUrl { get; set; } = "";
    public string ItemsBaseUrl { get; set; } = "";

    public string ShoppingListBaseUrl
    {
        get => ItemsBaseUrl;
        set => ItemsBaseUrl = value;
    }
}

