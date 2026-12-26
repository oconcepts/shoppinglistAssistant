using System.Net;
using System.Text;
using System.Text.Json;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Infrastructure.Search;

namespace ShoppingAssistant.Infrastructure.Search.Tests;

public sealed class SearchApiClientTests
{
    [Fact]
    public async Task SearchReturnsProductEntityFields()
    {
        const string responseJson =
            """{"products":[{"Id":"product-42","title":"Tomatoes","images":{"thumbnail":"tomatoes.jpg"},"packaging":"1 kg"}]}""";
        using var httpClient = new HttpClient(new StubHandler(responseJson))
        {
            BaseAddress = new Uri("http://localhost")
        };
        var client = new SearchApiClient(httpClient);

        var product = Assert.Single(await client.SearchAsync("tomatoes", CancellationToken.None));

        Assert.Equal("product-42", product.Id);
        Assert.Equal("Tomatoes", product.Title);
        Assert.Equal(JsonValueKind.Object, product.Images?.ValueKind);
        Assert.Equal("1 kg", product.Packaging?.GetString());
    }

    private sealed class StubHandler(string content) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(content, Encoding.UTF8, "application/json")
            });
        }
    }
}
