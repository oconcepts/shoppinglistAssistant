using ShoppingAssistant.Domain.Catalog;

namespace ShoppingAssistant.Features.RunList;

public interface IShoppingListApiClient
{
    Task<IReadOnlyList<Product>> GetItemsAsync(string listId, CancellationToken cancellationToken);

    Task<bool> AddItemAsync(
        string listId,
        IReadOnlyCollection<Product> items,
        CancellationToken cancellationToken);
}
