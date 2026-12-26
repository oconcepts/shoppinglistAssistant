using Microsoft.Extensions.DependencyInjection;

namespace ShoppingAssistant.Features.RunList;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRunListFeature(this IServiceCollection services)
    {
        services.AddSingleton<LinkBuilder>();
        services.AddScoped<IPlannerAgent, PlannerAgent>();
        services.AddScoped<IExecutorAgent, ExecutorAgent>();
        services.AddScoped<IResponseMessageGenerator, ResponseMessageGenerator>();
        services.AddScoped<Handler>();
        return services;
    }
}
