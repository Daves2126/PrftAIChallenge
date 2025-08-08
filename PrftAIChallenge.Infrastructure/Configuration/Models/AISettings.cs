namespace PrftAIChallenge.Infrastructure.Configuration.Models;

public class AISettings
{
    public AIProvidersConfig AIProviders { get; set; } = new();
    public List<AIModelConfig> AIEmbeddings { get; set; } = new();
    public List<AIModelConfig> AIModels { get; set; } = new();
    public Providers UseProviderForAIModels { get; set; }
    public Providers UseProviderForAIEmbeddings { get; set; }
}
