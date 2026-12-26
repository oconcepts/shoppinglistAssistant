using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ShoppingAssistant.Features.RunList;
using ShoppingAssistant.Infrastructure.Configuration;
using ShoppingAssistant.Infrastructure.Llm;
using ShoppingAssistant.Infrastructure.Search;
using ShoppingAssistant.Infrastructure.ShoppingLists;

namespace ShoppingAssistant.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<LlamaOptions>(configuration.GetSection("Llama"));
        services.Configure<ApiOptions>(configuration.GetSection("Apis"));

        services.AddHttpClient<ILlmClient, LlamaClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<LlamaOptions>>().Value;
            client.BaseAddress = new Uri(options.BaseUrl);
        });
        services.AddHttpClient<ISearchApiClient, SearchApiClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ApiOptions>>().Value;
            client.BaseAddress = new Uri(options.SearchBaseUrl);
        });
        services.AddHttpClient<IShoppingListApiClient, ShoppingListApiClient>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<ApiOptions>>().Value;
            client.BaseAddress = new Uri(options.ItemsBaseUrl);
        });

        return services;
    }
}
