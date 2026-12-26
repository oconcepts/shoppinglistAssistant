using ShoppingAssistant.Domain.Catalog;

namespace ShoppingAssistant.Features.RunList;

public sealed class ExecutorAgent : IExecutorAgent
{
    private readonly ISearchApiClient _searchApi;
    private readonly IShoppingListApiClient _itemsApi;
    private readonly LinkBuilder _linkBuilder;
    private readonly IPlannerAgent _planner;

    public ExecutorAgent(
        ISearchApiClient searchApi,
        IShoppingListApiClient itemsApi,
        LinkBuilder linkBuilder,
        IPlannerAgent planner)
    {
        _searchApi = searchApi;
        _itemsApi = itemsApi;
        _linkBuilder = linkBuilder;
        _planner = planner;
    }

    public async Task<IReadOnlyList<ActionOutcome>> ExecuteAsync(
        IReadOnlyList<PlannedAction> actions,
        string listId,
        string userInput,
        CancellationToken cancellationToken)
    {
        var outcomes = new ActionOutcome?[actions.Count];
        var pendingAdditions = new List<(int Index, string Action, Product Product)>();
        Task<IReadOnlyList<Product>>? existingItemsTask = null;

        for (var index = 0; index < actions.Count; index++)
        {
            var action = actions[index];
            try
            {
                switch (action.Action)
                {
                    case "add_item_to_list":
                        var item = action.Item;
                        if (string.IsNullOrWhiteSpace(item) && action.Items is { Count: > 0 })
                            item = action.Items[0].Title;

                        if (string.IsNullOrWhiteSpace(item))
                        {
                            outcomes[index] = new ActionOutcome(action.Action, false, "item is blank", null);
                            continue;
                        }

                        var searchResults = await _searchApi.SearchAsync(item, cancellationToken);
                        existingItemsTask ??= _itemsApi.GetItemsAsync(listId, cancellationToken);
                        var existingItems = await existingItemsTask;

                        var validation = await _planner.ValidateAddAsync(
                                item,
                                searchResults,
                                existingItems,
                                cancellationToken);

                        var selectedProduct = string.IsNullOrWhiteSpace(validation.ProductId)
                                ? null
                                : searchResults.FirstOrDefault(product =>
                                    string.Equals(product.Id, validation.ProductId, StringComparison.Ordinal));
                        if (selectedProduct is null)
                        {
                            outcomes[index] = new ActionOutcome(
                                action.Action,
                                false,
                                validation.Reason ?? "No matching product was returned by search.",
                                null);
                            continue;
                        }
                        if (validation.AlreadyInList)
                        {
                            outcomes[index] = new ActionOutcome(
                                action.Action,
                                false,
                                validation.Reason ?? "Product already in list.",
                                null);
                            continue;
                        }

                        if (!validation.ShouldAdd)
                        {
                            outcomes[index] = new ActionOutcome(
                                action.Action,
                                false,
                                validation.Reason ?? "No matching product to add.",
                                null);
                            continue;
                        }

                        action.Items = [selectedProduct];
                        pendingAdditions.Add((index, action.Action, selectedProduct));
                        break;
                    default:
                        outcomes[index] = new ActionOutcome(action.Action, false, "unsupported action", null);
                        continue;
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                outcomes[index] = new ActionOutcome(action.Action, false, exception.Message, null);
            }
        }

        if (pendingAdditions.Count > 0)
        {
            var products = pendingAdditions
                .Select(addition => addition.Product)
                .DistinctBy(product => product.Title, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            try
            {
                var added = await _itemsApi.AddItemAsync(listId, products, cancellationToken);
                foreach (var addition in pendingAdditions)
                {
                    outcomes[addition.Index] = new ActionOutcome(
                        addition.Action,
                        added,
                        added ? null : "external operation failed",
                        added ? _linkBuilder.Build(addition.Action, listId, userInput) : null,
                        added ? addition.Product.Title : null);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                foreach (var addition in pendingAdditions)
                {
                    outcomes[addition.Index] = new ActionOutcome(
                        addition.Action,
                        false,
                        exception.Message,
                        null);
                }
            }
        }

        return outcomes
            .Select(outcome => outcome ?? throw new InvalidOperationException("An action did not produce an outcome."))
            .ToArray();
    }

    private static bool HasSameId(Product existingProduct, Product selectedProduct)
    {
        return !string.IsNullOrWhiteSpace(selectedProduct.Id) &&
               string.Equals(existingProduct.Id, selectedProduct.Id, StringComparison.Ordinal);
    }

    private static Product? FindExactTitleMatch(
        IReadOnlyList<Product> searchResults,
        string requestedItem)
    {
        var exactMatches = searchResults
            .Where(product =>
                !string.IsNullOrWhiteSpace(product.Title) &&
                string.Equals(
                    product.Title.Trim(),
                    requestedItem.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToArray();

        return exactMatches.Length == 1 ? exactMatches[0] : null;
    }

    private static bool HasSameTitle(Product existingProduct, Product selectedProduct)
    {
        return !string.IsNullOrWhiteSpace(existingProduct.Title) &&
               string.Equals(
                   existingProduct.Title.Trim(),
                   selectedProduct.Title.Trim(),
                   StringComparison.OrdinalIgnoreCase);
    }

}
