namespace ShoppingAssistant.Features.RunList;

public interface ILlmClient
{
    Task<string> ChatAsync(
        string systemPrompt,
        string userPrompt,
        double temperature,
        CancellationToken cancellationToken);
}
