using Microsoft.Extensions.Options;
using ShoppingAssistant.Domain.Catalog;
using ShoppingAssistant.Features.RunList;

namespace ShoppingAssistant.Features.RunList.Tests;

public sealed class ExecutorAgentTests
{
    [Fact]
    public async Task NonAddActionsAreRejectedWithoutCallingExternalApis()
    {
        var search = new StubSearchApi();
        var items = new StubShoppingListApi();
        var executor = CreateExecutor(search, items);

        var outcomes = await executor.ExecuteAsync(
            [
                new PlannedAction { Action = "search_product", Query = "oat milk" },
                new PlannedAction { Action = "get_items_in_list" }
            ],
            "lst-42",
            "search oat milk and show my list",
            CancellationToken.None);

        Assert.Equal(2, outcomes.Count);
        Assert.All(outcomes, outcome => Assert.False(outcome.Ok));
        Assert.False(search.Called);
        Assert.False(items.GetCalled);
    }

    [Fact]
    public async Task BlankItemFailsWithoutCallingShoppingList()
    {
        var search = new StubSearchApi();
        var items = new StubShoppingListApi();
        var executor = CreateExecutor(search, items);

        var outcomes = await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = " " }],
            "lst-42",
            "add something",
            CancellationToken.None);

        Assert.False(items.AddCalled);
        var outcome = Assert.Single(outcomes);
        Assert.False(outcome.Ok);
        Assert.Null(outcome.Link);
    }

    [Fact]
    public async Task CancellationPropagates()
    {
        var search = new StubSearchApi { Cancel = true };
        var executor = CreateExecutor(search, new StubShoppingListApi());
        using var source = new CancellationTokenSource();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            executor.ExecuteAsync(
                [new PlannedAction { Action = "add_item_to_list", Item = "oat milk" }],
                "lst-42",
                "add oat milk",
                source.Token));
    }

    [Fact]
    public async Task AddItemSearchesAndGetsListBeforeAdding()
    {
        var calls = new List<string>();
        var search = new StubSearchApi
        {
            SearchResults = [new Product { Id = "oat-milk", Title = "Oat Milk" }],
            Calls = calls
        };
        var items = new StubShoppingListApi { Calls = calls };
        var planner = new StubPlanner { Calls = calls };
        var executor = CreateExecutor(search, items, planner);

        var outcomes = await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "milk" }],
            "lst-42",
            "add milk to my list",
            CancellationToken.None);

        Assert.True(search.Called);
        Assert.True(items.GetCalled);
        Assert.True(items.AddCalled);
        Assert.Equal(["search", "get", "validate", "add"], calls);
        var addedProduct = Assert.Single(items.AddedItems);
        Assert.Equal("oat-milk", addedProduct.Id);
        Assert.Equal("Oat Milk", addedProduct.Title);
        Assert.True(Assert.Single(outcomes).Ok);
    }

    [Fact]
    public async Task MultipleItemsAreAddedWithOneShoppingListApiCall()
    {
        var calls = new List<string>();
        var search = new StubSearchApi
        {
            SearchResults =
            [
                new Product { Id = "oat-milk", Title = "Oat Milk" },
                new Product { Id = "bread", Title = "Bread" }
            ],
            Calls = calls
        };
        var items = new StubShoppingListApi { Calls = calls };
        var executor = CreateExecutor(search, items, new StubPlanner { Calls = calls });

        var outcomes = await executor.ExecuteAsync(
            [
                new PlannedAction { Action = "add_item_to_list", Item = "oat milk" },
                new PlannedAction { Action = "add_item_to_list", Item = "bread" }
            ],
            "lst-42",
            "add oat milk and bread",
            CancellationToken.None);

        Assert.Equal(["search", "get", "validate", "search", "validate", "add"], calls);
        Assert.Equal(1, items.AddCalls);
        Assert.Equal(["Oat Milk", "Bread"], items.AddedItems.Select(product => product.Title));
        Assert.Equal(["Oat Milk", "Bread"], outcomes.Select(outcome => outcome.ProductTitle));
    }

    [Fact]
    public async Task PlannerSelectsAnExactSearchProductById()
    {
        var calls = new List<string>();
        var search = new StubSearchApi
        {
            SearchResults = [new Product { Id = "milk", Title = "Milk" }],
            Calls = calls
        };
        var items = new StubShoppingListApi { Calls = calls };
        var planner = new StubPlanner
        {
            Calls = calls,
            Validation = new ProductValidationResult
            {
                ShouldAdd = true,
                ProductId = "milk"
            }
        };
        var executor = CreateExecutor(search, items, planner);

        var outcome = Assert.Single(await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "milk" }],
            "lst-42",
            "add milk",
            CancellationToken.None));

        Assert.True(outcome.Ok);
        Assert.Equal("Milk", outcome.ProductTitle);
        Assert.Equal(["search", "get", "validate", "add"], calls);
        Assert.Equal("Milk", Assert.Single(items.AddedItems).Title);
    }

    [Theory]
    [InlineData("oat-milk", "Different title")]
    [InlineData("other-product", " OAT MILK ")]
    public async Task ExistingProductIdOrTitleSkipsPatch(string existingId, string existingTitle)
    {
        var search = new StubSearchApi
        {
            SearchResults = [new Product { Id = "oat-milk", Title = "Oat Milk" }]
        };
        var items = new StubShoppingListApi
        {
            ExistingItems = [new Product { Id = existingId, Title = existingTitle }]
        };
        var planner = new StubPlanner
        {
            Validation = new ProductValidationResult
            {
                ShouldAdd = true,
                AlreadyInList = false,
                ProductId = "oat-milk"
            }
        };
        var executor = CreateExecutor(search, items, planner);

        var outcomes = await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "milk" }],
            "lst-42",
            "add milk to my list",
            CancellationToken.None);

        Assert.True(search.Called);
        Assert.True(items.GetCalled);
        Assert.False(items.AddCalled);
        var outcome = Assert.Single(outcomes);
        Assert.False(outcome.Ok);
        Assert.Equal("Selected product is already in the shopping list.", outcome.Error);
    }

    [Fact]
    public async Task ExactSearchResultIsNotAddedWithoutPlannerProductId()
    {
        var search = new StubSearchApi
        {
            SearchResults = [new Product { Id = "water", Title = "Water" }]
        };
        var items = new StubShoppingListApi
        {
            ExistingItems = [new Product { Id = "oat-milk", Title = "Oat Milk" }]
        };
        var planner = new StubPlanner
        {
            Validation = new ProductValidationResult
            {
                ShouldAdd = false,
                AlreadyInList = false,
                Reason = "Planner did not select a search result."
            }
        };
        var executor = CreateExecutor(search, items, planner);

        var outcome = Assert.Single(await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "water" }],
            "lst-42",
            "add water",
            CancellationToken.None));

        Assert.False(outcome.Ok);
        Assert.Equal("Planner did not select a product from the search results.", outcome.Error);
        Assert.False(items.AddCalled);
    }

    [Fact]
    public async Task IgnoresPlannerDuplicateReasonWhenSelectedProductDoesNotMatchExistingList()
    {
        var search = new StubSearchApi
        {
            SearchResults = [new Product { Id = "lettuce", Title = "Lettuce" }]
        };
        var items = new StubShoppingListApi
        {
            ExistingItems = [new Product { Id = "oat-milk", Title = "Oat Milk" }]
        };
        var planner = new StubPlanner
        {
            Validation = new ProductValidationResult
            {
                ShouldAdd = false,
                AlreadyInList = true,
                ProductId = "lettuce",
                Reason = "Title 'Oat Milk' matches requestedItem 'lechuga' exactly (case-insensitive)."
            }
        };
        var executor = CreateExecutor(search, items, planner);

        var outcome = Assert.Single(await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "lechuga" }],
            "lst-42",
            "añade lechuga",
            CancellationToken.None));

        Assert.True(outcome.Ok);
        Assert.Equal("Lettuce", outcome.ProductTitle);
        Assert.True(items.AddCalled);
        Assert.Equal("lettuce", Assert.Single(items.AddedItems).Id);
    }

    [Fact]
    public async Task DoesNotAddWhenPlannerRejectsSearchResults()
    {
        var search = new StubSearchApi { SearchResults = [] };
        var items = new StubShoppingListApi();
        var planner = new StubPlanner
        {
            Validation = new ProductValidationResult
            {
                ShouldAdd = false,
                Reason = "No matching product."
            }
        };
        var executor = CreateExecutor(search, items, planner);

        var outcomes = await executor.ExecuteAsync(
            [new PlannedAction { Action = "add_item_to_list", Item = "tomatoes" }],
            "lst-42",
            "añade tomates",
            CancellationToken.None);

        Assert.True(items.GetCalled);
        Assert.False(items.AddCalled);
        Assert.False(Assert.Single(outcomes).Ok);
    }

    private static ExecutorAgent CreateExecutor(
        StubSearchApi search,
        StubShoppingListApi items,
        StubPlanner? planner = null)
    {
        var linkBuilder = new LinkBuilder(
            Microsoft.Extensions.Options.Options.Create(
                new ShoppingAssistant.Features.RunList.Options()));
        return new ExecutorAgent(search, items, linkBuilder, planner ?? new StubPlanner());
    }

    private sealed class StubSearchApi : ISearchApiClient
    {
        public bool Called { get; private set; }
        public bool Cancel { get; init; }
        public IReadOnlyList<Product> SearchResults { get; init; } =
            [new Product { Id = "oat-milk", Title = "Oat Milk" }];
        public List<string>? Calls { get; init; }

        public Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken)
        {
            if (Cancel)
                throw new OperationCanceledException(cancellationToken);
            Called = true;
            Calls?.Add("search");
            return Task.FromResult(SearchResults);
        }
    }

    private sealed class StubShoppingListApi : IShoppingListApiClient
    {
        public bool GetCalled { get; private set; }
        public bool AddCalled { get; private set; }
        public int AddCalls { get; private set; }
        public IReadOnlyList<Product> ExistingItems { get; init; } = [];
        public IReadOnlyList<Product> AddedItems { get; private set; } = [];
        public List<string>? Calls { get; init; }

        public Task<IReadOnlyList<Product>> GetItemsAsync(string listId, CancellationToken cancellationToken)
        {
            GetCalled = true;
            Calls?.Add("get");
            return Task.FromResult(ExistingItems);
        }

        public Task<bool> AddItemAsync(
            string listId,
            IReadOnlyCollection<Product> items,
            CancellationToken cancellationToken)
        {
            AddCalled = true;
            AddCalls++;
            Calls?.Add("add");
            AddedItems = items.ToArray();
            return Task.FromResult(true);
        }
    }

    private sealed class StubPlanner : IPlannerAgent
    {
        public ProductValidationResult? Validation { get; init; }

        public List<string>? Calls { get; init; }

        public Task<PlanResult> PlanAsync(string message, CancellationToken cancellationToken)
        {
            return Task.FromResult(new PlanResult([]));
        }

        public Task<ProductValidationResult> ValidateAddAsync(
            string requestedItem,
            IReadOnlyList<Product> searchResults,
            IReadOnlyList<Product> existingProducts,
            CancellationToken cancellationToken)
        {
            Calls?.Add("validate");
            if (Validation is not null)
                return Task.FromResult(Validation);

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
                ProductId = product?.Id
            });
        }
    }
}
