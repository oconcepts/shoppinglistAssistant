using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Features.RunList;

namespace ShoppingAssistant.IntegrationTests;

public sealed class ApiIntegrationTests
{
    [Theory]
    [InlineData("añade tomates a mis lista", "tomates", "Tomatoes", "Producto Tomatoes añadido a la lista de la compra")]
    [InlineData("añade tomates", "tomates", "Tomatoes", "Producto Tomatoes añadido a la lista de la compra")]
    [InlineData("add milk", "milk", "Milk", "Product Milk added to shopping list")]
    public async Task AddPromptsRunTheFullFlowInOrder(
        string message,
        string requestedItem,
        string matchedProduct,
        string expectedMessage)
    {
        var scenario = new Scenario
        {
            ItemsToAdd = [requestedItem],
            SearchResults = [new Product { Id = "product-1", Title = matchedProduct }]
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", message);
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal(message, body.Message);
        Assert.Equal(expectedMessage, body.Response);
        Assert.Single(body.Outcomes);
        Assert.True(body.Outcomes[0].Ok);
        Assert.NotNull(body.Outcomes[0].Link);
        Assert.Equal(
            [$"search:{requestedItem}", "get:lst-42", "validate", $"add:{matchedProduct}"],
            scenario.Calls);
        Assert.Equal([requestedItem], scenario.ValidatedRequestedItems);
        Assert.Equal([matchedProduct], scenario.ValidatedSearchResults.Single().Select(product => product.Title));
        Assert.Empty(scenario.ValidatedExistingItems.Single());
    }

    [Fact]
    public async Task MultipleProductsAreAddedInOneBatchWithOneLocalizedMessage()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["leche", "pan"],
            SearchResults =
            [
                new Product { Id = "milk", Title = "Leche" },
                new Product { Id = "bread", Title = "Pan" }
            ]
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "añade leche y pan");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("añade leche y pan", body.Message);
        Assert.Equal("Productos Leche, Pan añadidos a la lista de la compra", body.Response);
        Assert.Equal(
            ["search:leche", "get:lst-42", "validate", "search:pan", "validate", "add:Leche,Pan"],
            scenario.Calls);
        Assert.Equal(1, scenario.AddCalls);
        Assert.Equal(["Leche", "Pan"], scenario.AddedItems.Single().Select(product => product.Title));
        Assert.Equal(["milk", "bread"], scenario.AddedItems.Single().Select(product => product.Id));
        Assert.Equal(2, body.Outcomes.Count);
        Assert.All(body.Outcomes, outcome => Assert.True(outcome.Ok));
        Assert.All(body.Outcomes, outcome => Assert.NotNull(outcome.Link));
    }

    [Fact]
    public async Task UnsupportedPromptReturnsPlannerResponseWithoutExternalCalls()
    {
        var scenario = new Scenario { SupportedAddRequest = false };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "What is the weather?");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Empty(body.Outcomes);
        Assert.Equal("What is the weather?", body.Message);
        Assert.Equal("No products were added to your shopping list.", body.Response);
        Assert.Empty(scenario.Calls);
    }

    [Fact]
    public async Task PlannerReportedAlreadyListedProductIsNotAddedAgain()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["tomatoes"],
            SearchResults = [new Product { Id = "tomatoes", Title = "Tomatoes" }],
            ExistingItems = [new Product { Id = "tomatoes", Title = "Tomatoes" }]
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "añade tomates");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var outcome = Assert.Single(body.Outcomes);
        Assert.False(outcome.Ok);
        Assert.Equal("Selected product is already in the shopping list.", outcome.Error);
        Assert.Equal("añade tomates", body.Message);
        Assert.Equal("No se añadieron productos a la lista de la compra.", body.Response);
        Assert.Equal(["search:tomatoes", "get:lst-42", "validate"], scenario.Calls);
        Assert.Equal(["Tomatoes"], scenario.ValidatedExistingItems.Single().Select(product => product.Title));
    }

    [Fact]
    public async Task WaterIsAddedWhenListContainsUnrelatedOatMilk()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["water"],
            SearchResults = [new Product { Id = "water", Title = "Water" }],
            ExistingItems = [new Product { Id = "oat-milk", Title = "Oat Milk" }]
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "add water");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Product Water added to shopping list", body.Response);
        Assert.True(Assert.Single(body.Outcomes).Ok);
        Assert.Equal(1, scenario.AddCalls);
        Assert.Equal("water", Assert.Single(scenario.AddedItems.Single()).Id);
    }

    [Fact]
    public async Task AcceptLanguageHeaderIsForwardedToResponseGenerator()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["milk"],
            SearchResults = [new Product { Id = "milk", Title = "Milk" }]
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/list/run")
        {
            Content = JsonContent.Create(new { listId = "lst-42", message = "add milk" })
        };
        request.Headers.AcceptLanguage.ParseAdd("es");

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("Producto Milk añadido a la lista de la compra", body.Response);
        Assert.Equal("es", scenario.ObservedAcceptLanguage);
    }

    [Fact]
    public async Task MissingSearchMatchDoesNotAddProduct()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["tomatoes"],
            SearchResults = []
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "añade tomates");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.False(Assert.Single(body.Outcomes).Ok);
        Assert.Equal("añade tomates", body.Message);
        Assert.Equal("No se añadieron productos a la lista de la compra.", body.Response);
        Assert.Equal(["search:tomatoes", "get:lst-42", "validate"], scenario.Calls);
    }

    [Fact]
    public async Task FailedShoppingListUpdateReturnsFailedOutcome()
    {
        var scenario = new Scenario
        {
            ItemsToAdd = ["milk"],
            SearchResults = [new Product { Id = "milk", Title = "Milk" }],
            AddSucceeds = false
        };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, "lst-42", "add milk");
        var body = await response.Content.ReadFromJsonAsync<RunResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.False(Assert.Single(body.Outcomes).Ok);
        Assert.Equal("add milk", body.Message);
        Assert.Null(Assert.Single(body.Outcomes).Link);
        Assert.Equal("No products were added to your shopping list.", body.Response);
        Assert.Equal(
            ["search:milk", "get:lst-42", "validate", "add:Milk"],
            scenario.Calls);
    }

    [Theory]
    [InlineData("", "add milk")]
    [InlineData("lst-42", "")]
    public async Task InvalidRequestReturnsBadRequestWithoutPlanning(string listId, string message)
    {
        var scenario = new Scenario { ItemsToAdd = ["milk"] };
        using var factory = CreateFactory(scenario);
        using var client = factory.CreateClient();

        var response = await PostRunAsync(client, listId, message);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, scenario.PlanCalls);
        Assert.Empty(scenario.Calls);
    }

    private static WebApplicationFactory<Program> CreateFactory(Scenario scenario)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IPlannerAgent>();
                services.AddSingleton<IPlannerAgent>(new StubPlanner(scenario));

                services.RemoveAll<ISearchApiClient>();
                services.AddSingleton<ISearchApiClient>(new StubSearchApi(scenario));

                services.RemoveAll<IShoppingListApiClient>();
                services.AddSingleton<IShoppingListApiClient>(new StubShoppingListApi(scenario));

                services.RemoveAll<IExecutorAgent>();
                services.AddScoped<IExecutorAgent>(serviceProvider =>
                    new ExecutorAgent(
                        serviceProvider.GetRequiredService<ISearchApiClient>(),
                        serviceProvider.GetRequiredService<IShoppingListApiClient>(),
                        serviceProvider.GetRequiredService<LinkBuilder>(),
                        serviceProvider.GetRequiredService<IPlannerAgent>()));

                services.RemoveAll<IResponseMessageGenerator>();
                services.AddSingleton<IResponseMessageGenerator>(new StubResponseMessageGenerator(scenario));
            });
        });
    }

    private static Task<HttpResponseMessage> PostRunAsync(
        HttpClient client,
        string listId,
        string message)
    {
        return client.PostAsJsonAsync("/api/list/run", new { listId, message });
    }

    private sealed class Scenario
    {
        public bool SupportedAddRequest { get; init; } = true;
        public IReadOnlyList<string> ItemsToAdd { get; init; } = [];
        public IReadOnlyList<Product> SearchResults { get; init; } = [];
        public IReadOnlyList<Product> ExistingItems { get; init; } = [];
        public bool AddSucceeds { get; init; } = true;
        public int PlanCalls { get; set; }
        public int AddCalls { get; set; }
        public string? ObservedAcceptLanguage { get; set; }
        public List<string> Calls { get; } = [];
        public List<IReadOnlyList<Product>> AddedItems { get; } = [];
        public List<string> ValidatedRequestedItems { get; } = [];
        public List<IReadOnlyList<Product>> ValidatedSearchResults { get; } = [];
        public List<IReadOnlyList<Product>> ValidatedExistingItems { get; } = [];
    }

    private sealed class StubPlanner(Scenario scenario) : IPlannerAgent
    {
        public Task<PlanResult> PlanAsync(string message, CancellationToken cancellationToken)
        {
            scenario.PlanCalls++;
            if (!scenario.SupportedAddRequest)
                return Task.FromResult(new PlanResult([], "I can help add items to your shopping list."));

            var actions = scenario.ItemsToAdd
                .Select(item => new PlannedAction { Action = "add_item_to_list", Item = item })
                .ToList();
            return Task.FromResult(new PlanResult(actions, "Adding items to your shopping list."));
        }

        public Task<ProductValidationResult> ValidateAddAsync(
            string requestedItem,
            IReadOnlyList<Product> searchResults,
            IReadOnlyList<Product> existingProducts,
            CancellationToken cancellationToken)
        {
            scenario.Calls.Add("validate");
            scenario.ValidatedRequestedItems.Add(requestedItem);
            scenario.ValidatedSearchResults.Add(searchResults.ToArray());
            scenario.ValidatedExistingItems.Add(existingProducts.ToArray());

            var product = searchResults.FirstOrDefault(candidate =>
                             candidate.Title.Contains(requestedItem, StringComparison.OrdinalIgnoreCase))
                         ?? searchResults.FirstOrDefault();
            var alreadyInList = product is not null && existingProducts.Any(existing =>
                string.Equals(existing.Id, product.Id, StringComparison.Ordinal) ||
                string.Equals(existing.Title, product.Title, StringComparison.OrdinalIgnoreCase));
            return Task.FromResult(new ProductValidationResult
            {
                ShouldAdd = product is not null && !alreadyInList,
                AlreadyInList = alreadyInList,
                ProductId = product?.Id,
                Reason = product is null ? "No matching product was found." : null
            });
        }
    }

    private sealed class StubSearchApi(Scenario scenario) : ISearchApiClient
    {
        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken)
        {
            scenario.Calls.Add($"search:{query}");
            return Task.FromResult(scenario.SearchResults);
        }
    }

    private sealed class StubShoppingListApi(Scenario scenario) : IShoppingListApiClient
    {
        public Task<IReadOnlyList<Product>> GetItemsAsync(string listId, CancellationToken cancellationToken)
        {
            scenario.Calls.Add($"get:{listId}");
            return Task.FromResult(scenario.ExistingItems);
        }

        public Task<bool> AddItemAsync(
            string listId,
            IReadOnlyCollection<Product> items,
            CancellationToken cancellationToken)
        {
            scenario.Calls.Add($"add:{string.Join(",", items.Select(product => product.Title))}");
            scenario.AddCalls++;
            scenario.AddedItems.Add(items.ToArray());
            return Task.FromResult(scenario.AddSucceeds);
        }
    }

    private sealed class StubResponseMessageGenerator(Scenario scenario) : IResponseMessageGenerator
    {
        public Task<string> GenerateAsync(
            string userRequest,
            IReadOnlyList<string> addedProductTitles,
            string acceptLanguage,
            CancellationToken cancellationToken)
        {
            scenario.ObservedAcceptLanguage = acceptLanguage;
            var isSpanish = acceptLanguage.StartsWith("es", StringComparison.OrdinalIgnoreCase) ||
                            userRequest.Contains("añade", StringComparison.OrdinalIgnoreCase);
            if (addedProductTitles.Count == 0)
            {
                return Task.FromResult(isSpanish
                    ? "No se añadieron productos a la lista de la compra."
                    : "No products were added to your shopping list.");
            }

            var products = string.Join(", ", addedProductTitles);
            var message = isSpanish
                ? addedProductTitles.Count == 1
                    ? $"Producto {products} añadido a la lista de la compra"
                    : $"Productos {products} añadidos a la lista de la compra"
                : addedProductTitles.Count == 1
                    ? $"Product {products} added to shopping list"
                    : $"Products {products} added to shopping list";
            return Task.FromResult(message);
        }
    }
}
