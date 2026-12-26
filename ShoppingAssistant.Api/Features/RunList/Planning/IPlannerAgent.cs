using ShoppingAssistant.Domain.Catalog;

namespace ShoppingAssistant.Features.RunList;

public interface IPlannerAgent
{
    Task<PlanResult> PlanAsync(string message, CancellationToken cancellationToken);
    Task<ProductValidationResult> ValidateAddAsync(
        string requestedItem,
        IReadOnlyList<Product> searchResults,
        IReadOnlyList<Product> existingProducts,
        CancellationToken cancellationToken);
}
