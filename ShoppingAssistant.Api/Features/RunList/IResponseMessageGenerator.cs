namespace ShoppingAssistant.Features.RunList;

public interface IResponseMessageGenerator
{
    Task<string> GenerateAsync(
        string userRequest,
        IReadOnlyList<string> addedProductTitles,
        CancellationToken cancellationToken);
}
