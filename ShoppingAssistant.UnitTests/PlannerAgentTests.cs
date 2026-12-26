using System.Net;
using System.Text;
using System.Text.Json;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Features.RunList;
using ShoppingAssistant.Infrastructure.Configuration;
using ShoppingAssistant.Infrastructure.Llm;

namespace ShoppingAssistant.Features.RunList.Tests;

public sealed class PlannerAgentTests
{
    [Fact]
    public async Task ParsesMarkdownWrappedAddAction()
    {
        var llama = CreateLlamaClient(
            "```json\n{\"actions\":[{\"action\":\"add_item_to_list\",\"item\":\"oat milk\"}],\"response\":\"Adding oat milk.\"}\n```");
        var planner = new PlannerAgent(llama);

        var plan = await planner.PlanAsync("add oat milk to my list", CancellationToken.None);

        var action = Assert.Single(plan.Actions);
        Assert.Equal("add_item_to_list", action.Action);
        Assert.Equal("oat milk", action.Item);
        Assert.Equal("Adding oat milk.", plan.Response);
    }

    [Fact]
    public async Task UnsupportedActionReturnsPlannerResponseWithoutActions()
    {
        var llama = CreateLlamaClient(
            "{\"actions\":[{\"action\":\"search_product\",\"query\":\"oat milk\"}],\"response\":\"I can only add items.\"}");
        var planner = new PlannerAgent(llama);

        var plan = await planner.PlanAsync("search for oat milk", CancellationToken.None);

        Assert.Empty(plan.Actions);
        Assert.Equal(
            "I can help add items to your shopping list. Tell me what you'd like to add.",
            plan.Response);
    }

    [Fact]
    public async Task NonAddRequestGetsFallbackResponse()
    {
        var llama = CreateLlamaClient(
            "{\"actions\":[],\"response\":\"Check a weather app for today's forecast.\"}");
        var planner = new PlannerAgent(llama);

        var plan = await planner.PlanAsync("What is the weather?", CancellationToken.None);

        Assert.Empty(plan.Actions);
        Assert.Equal(
            "I can help add items to your shopping list. Tell me what you'd like to add.",
            plan.Response);
    }

    [Fact]
    public async Task InvalidJsonReturnsEmptyList()
    {
        var llama = CreateLlamaClient("{not-json}");
        var planner = new PlannerAgent(llama);

        var plan = await planner.PlanAsync("add oat milk", CancellationToken.None);

        Assert.Empty(plan.Actions);
        Assert.False(string.IsNullOrWhiteSpace(plan.Response));
    }

    [Fact]
    public async Task ValidatesSearchAndListResultsThroughLlama()
    {
        var handler = new StubHandler(
            "{\"shouldAdd\":true,\"alreadyInList\":false,\"productId\":\"tomatoes\",\"reason\":\"Not already listed.\"}");
        var llama = CreateLlamaClient(handler);
        var planner = new PlannerAgent(llama);
        var searchProduct = new Product
        {
            Id = "tomatoes",
            Title = "Tomatoes",
            Images = JsonSerializer.SerializeToElement(new { thumbnail = "tomatoes.jpg" }),
            Packaging = JsonSerializer.SerializeToElement("500 g")
        };
        var existingProduct = new Product
        {
            Id = "milk",
            Title = "Milk",
            Images = JsonSerializer.SerializeToElement(new { thumbnail = "milk.jpg" }),
            Packaging = JsonSerializer.SerializeToElement("1 L")
        };

        var result = await planner.ValidateAddAsync(
            "tomatoes",
            [searchProduct],
            [existingProduct],
            CancellationToken.None);

        Assert.True(result.ShouldAdd);
        Assert.False(result.AlreadyInList);
        Assert.Equal("tomatoes", result.ProductId);

        using var request = JsonDocument.Parse(handler.RequestBody!);
        var messages = request.RootElement.GetProperty("messages");
        using var validationInput = JsonDocument.Parse(messages[1].GetProperty("content").GetString()!);
        Assert.Equal("tomatoes", validationInput.RootElement.GetProperty("requestedItem").GetString());
        var serializedSearchProduct = Assert.Single(validationInput.RootElement
            .GetProperty("searchResults").EnumerateArray());
        var serializedExistingProduct = Assert.Single(validationInput.RootElement
            .GetProperty("existingProducts").EnumerateArray());
        Assert.Equal("tomatoes", serializedSearchProduct.GetProperty("id").GetString());
        Assert.Equal("tomatoes.jpg", serializedSearchProduct.GetProperty("images")
            .GetProperty("thumbnail").GetString());
        Assert.Equal("500 g", serializedSearchProduct.GetProperty("packaging").GetString());
        Assert.Equal("milk", serializedExistingProduct.GetProperty("id").GetString());
        Assert.Equal("milk.jpg", serializedExistingProduct.GetProperty("images")
            .GetProperty("thumbnail").GetString());
        Assert.Equal("1 L", serializedExistingProduct.GetProperty("packaging").GetString());
    }

    private static LlamaClient CreateLlamaClient(string content)
    {
        return CreateLlamaClient(new StubHandler(content));
    }

    private static LlamaClient CreateLlamaClient(StubHandler handler)
    {
        var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        };
        return new LlamaClient(
            httpClient,
            Microsoft.Extensions.Options.Options.Create(new LlamaOptions()));
    }

    private sealed class StubHandler(string content) : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            var json = "{\"choices\":[{\"message\":{\"content\":" +
                       System.Text.Json.JsonSerializer.Serialize(content) +
                       "}}]}";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        }
    }
}
