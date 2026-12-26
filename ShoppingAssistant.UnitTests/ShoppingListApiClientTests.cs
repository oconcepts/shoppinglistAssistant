using System.Net;
using System.Text;
using System.Text.Json;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Infrastructure.ShoppingLists;

namespace ShoppingAssistant.Infrastructure.ShoppingLists.Tests;

public sealed class ShoppingListApiClientTests
{
    [Fact]
    public async Task GetItemsReturnsProductEntities()
    {
        var handler = new CapturingHandler(
            """{"items":[{"id":"milk-1","title":"Milk","images":{"thumbnail":"milk.jpg"},"packaging":"1 L"}]}""");
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        };
        var client = new ShoppingListApiClient(httpClient);

        var product = Assert.Single(await client.GetItemsAsync("list-42", CancellationToken.None));

        Assert.Equal("milk-1", product.Id);
        Assert.Equal("Milk", product.Title);
        Assert.Equal("milk.jpg", product.Images!.Value.GetProperty("thumbnail").GetString());
        Assert.Equal("1 L", product.Packaging!.Value.GetString());
    }

    [Fact]
    public async Task AddItemSendsProductsInThePatchBody()
    {
        var handler = new CapturingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("http://localhost")
        };
        var client = new ShoppingListApiClient(httpClient);
        var product = new Product
        {
            Id = "milk-1",
            Title = "Milk",
            Images = JsonSerializer.SerializeToElement(new { thumbnail = "milk.jpg" }),
            Packaging = JsonSerializer.SerializeToElement("1 L")
        };

        var succeeded = await client.AddItemAsync("list-42", [product], CancellationToken.None);

        Assert.True(succeeded);
        using var body = JsonDocument.Parse(handler.RequestBody!);
        var sentProduct = Assert.Single(body.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal("milk-1", sentProduct.GetProperty("id").GetString());
        Assert.Equal("Milk", sentProduct.GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Object, sentProduct.GetProperty("images").ValueKind);
        Assert.Equal("1 L", sentProduct.GetProperty("packaging").GetString());
    }

    private sealed class CapturingHandler(string responseBody = "{}") : HttpMessageHandler
    {
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            if (request.Content is not null)
                RequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(responseBody, Encoding.UTF8, "application/json")
            };
        }
    }
}
