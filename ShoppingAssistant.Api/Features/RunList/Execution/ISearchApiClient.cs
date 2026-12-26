using ShoppingAssistant.Domain.Catalog;

namespace ShoppingAssistant.Features.RunList;

public interface ISearchApiClient
{
    Task<IReadOnlyList<Product>> SearchAsync(string query, CancellationToken cancellationToken);
}
