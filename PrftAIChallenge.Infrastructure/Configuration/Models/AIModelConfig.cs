using Microsoft.SemanticKernel;

namespace PrftAIChallenge.Infrastructure.Configuration.Models;

public class AIModelConfig
{
    public Providers Provider { get; set; }
    public string ModelId { get; set; } = string.Empty;
    public PromptExecutionSettings PromptExecutionSettings { get; set; } = new();
}
