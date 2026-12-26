using System.Text.Json;
using ShoppingAssistant.Features.RunList;

namespace ShoppingAssistant.Features.RunList.Tests;

public sealed class ResponseMessageGeneratorTests
{
    [Fact]
    public async Task GeneratesResponseFromTheUserRequestAndSuccessfullyAddedProducts()
    {
        var llamaClient = new CapturingLlmClient("Milk was added to your shopping list.");
        var generator = new ResponseMessageGenerator(llamaClient);

        var message = await generator.GenerateAsync(
            "add milk",
            ["Milk"],
            CancellationToken.None);

        Assert.Equal("Milk was added to your shopping list.", message);
        Assert.Equal(0.0, llamaClient.Temperature);
        using var context = JsonDocument.Parse(llamaClient.UserPrompt);
        Assert.Equal("add milk", context.RootElement.GetProperty("userRequest").GetString());
        Assert.Equal(
            "Milk",
            context.RootElement.GetProperty("addedProductTitles")[0].GetString());
    }

    [Fact]
    public async Task RejectsAnEmptyGeneratedMessage()
    {
        var generator = new ResponseMessageGenerator(new CapturingLlmClient(" "));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            generator.GenerateAsync("add milk", [], CancellationToken.None));
    }

    private sealed class CapturingLlmClient(string response) : ILlmClient
    {
        public string SystemPrompt { get; private set; } = "";
        public string UserPrompt { get; private set; } = "";
        public double Temperature { get; private set; }

        public Task<string> ChatAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            CancellationToken cancellationToken)
        {
            SystemPrompt = systemPrompt;
            UserPrompt = userPrompt;
            Temperature = temperature;
            return Task.FromResult(response);
        }
    }
}
