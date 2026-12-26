using Microsoft.Extensions.Options;

namespace ShoppingAssistant.Features.RunList;

public sealed class LinkBuilder
{
    private readonly Options _options;

    public LinkBuilder(IOptions<Options> options)
    {
        _options = options.Value;
    }

    public string? Build(string action, string listId, string userInput)
    {
        var baseUrl = _options.DeepLinkBaseUrl.TrimEnd('/');

        return action switch
        {
            "search_product" =>
                $"{baseUrl}/search?q={Uri.EscapeDataString(userInput)}",
            "get_items_in_list" or "add_item_to_list" or "add_item_in_list" =>
                $"{baseUrl}/lists/{Uri.EscapeDataString(listId)}",
            _ => null
        };
    }
}
