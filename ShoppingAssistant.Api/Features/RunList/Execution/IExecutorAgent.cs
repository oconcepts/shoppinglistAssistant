namespace ShoppingAssistant.Features.RunList;

public interface IExecutorAgent
{
    Task<IReadOnlyList<ActionOutcome>> ExecuteAsync(
        IReadOnlyList<PlannedAction> actions,
        string listId,
        string userInput,
        CancellationToken cancellationToken);
}
