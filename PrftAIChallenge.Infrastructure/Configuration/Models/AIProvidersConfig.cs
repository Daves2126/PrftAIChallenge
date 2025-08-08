namespace PrftAIChallenge.Infrastructure.Configuration.Models;

public class AIProvidersConfig
{
    public ProviderConfig? AzureOpenAI { get; set; } = new();
    public ProviderConfig? Ollama { get; set; } = new();
}
