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
            "en-US",
            CancellationToken.None);

        Assert.Equal("Milk was added to your shopping list.", message);
        Assert.Equal(0.0, llamaClient.Temperature);
        Assert.Contains("Base the outcome only on addedProductTitles", llamaClient.SystemPrompt);
        Assert.Contains("if empty, clearly say no products were added", llamaClient.SystemPrompt);
        using var context = JsonDocument.Parse(llamaClient.UserPrompt);
        Assert.Equal("add milk", context.RootElement.GetProperty("userRequest").GetString());
        Assert.Equal("en-US", context.RootElement.GetProperty("acceptLanguage").GetString());
        Assert.Equal(
            "Milk",
            context.RootElement.GetProperty("addedProductTitles")[0].GetString());
    }

    [Fact]
    public async Task UsesAcceptLanguageToInstructLlmInsteadOfInferringFromRequest()
    {
        var llamaClient = new CapturingLlmClient("Producto Milk añadido a la lista de la compra.");
        var generator = new ResponseMessageGenerator(llamaClient);

        var message = await generator.GenerateAsync(
            "add milk",
            ["Milk"],
            "es-ES",
            CancellationToken.None);

        Assert.Equal("Producto Milk añadido a la lista de la compra.", message);
        Assert.Contains("highest-q language from acceptLanguage", llamaClient.SystemPrompt);
        using var context = JsonDocument.Parse(llamaClient.UserPrompt);
        Assert.Equal("es-ES", context.RootElement.GetProperty("acceptLanguage").GetString());
    }

    [Fact]
    public async Task RejectsAnEmptyGeneratedMessage()
    {
        var generator = new ResponseMessageGenerator(new CapturingLlmClient(" "));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            generator.GenerateAsync("add milk", ["Milk"], "", CancellationToken.None));
    }

    [Fact]
    public async Task NoAddedProductsAlwaysProducesLocalizedFailureInsteadOfRepeatingRequest()
    {
        var llamaClient = new CapturingLlmClient("¡Añade leche a mi lista!");
        var generator = new ResponseMessageGenerator(llamaClient);

        var message = await generator.GenerateAsync(
            "añade leche a mi lista",
            [],
            "en-US;q=0.5, es-ES;q=0.9",
            CancellationToken.None);

        Assert.Equal("No se añadieron productos a la lista de la compra.", message);
        Assert.Equal(0, llamaClient.CallCount);
    }

    private sealed class CapturingLlmClient(string response) : ILlmClient
    {
        public string SystemPrompt { get; private set; } = "";
        public string UserPrompt { get; private set; } = "";
        public double Temperature { get; private set; }
        public int CallCount { get; private set; }

        public Task<string> ChatAsync(
            string systemPrompt,
            string userPrompt,
            double temperature,
            CancellationToken cancellationToken)
        {
            CallCount++;
            SystemPrompt = systemPrompt;
            UserPrompt = userPrompt;
            Temperature = temperature;
            return Task.FromResult(response);
        }
    }
}
