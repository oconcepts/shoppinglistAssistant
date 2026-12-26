namespace ShoppingAssistant.Features.RunList;

public sealed class Handler
{
    private readonly IPlannerAgent _planner;
    private readonly IExecutorAgent _executor;
    private readonly IResponseMessageGenerator _responseMessageGenerator;

    public Handler(
        IPlannerAgent planner,
        IExecutorAgent executor,
        IResponseMessageGenerator responseMessageGenerator)
    {
        _planner = planner;
        _executor = executor;
        _responseMessageGenerator = responseMessageGenerator;
    }

    public async Task<RunResponse> HandleAsync(
        RunRequest request,
        string acceptLanguage,
        CancellationToken cancellationToken)
    {
        var plan = await _planner.PlanAsync(request.Message, cancellationToken);
        var outcomes = await _executor.ExecuteAsync(
            plan.Actions,
            request.ListId,
            request.Message,
            cancellationToken);
        var addedProductTitles = outcomes
            .Where(outcome => outcome.ProductTitle is not null)
            .Select(outcome => outcome.ProductTitle!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var message = await _responseMessageGenerator.GenerateAsync(
            request.Message,
            addedProductTitles,
            acceptLanguage,
            cancellationToken);

        return new RunResponse(
            request.ListId,
            request.Message,
            message,
            outcomes);
    }
}
