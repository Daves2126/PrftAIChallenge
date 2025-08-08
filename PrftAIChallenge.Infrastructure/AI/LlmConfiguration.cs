namespace PrftAIChallenge.Infrastructure.AI;

public class LlmConfiguration
{
    public required string Model { get; init; }
    public required string Endpoint { get; init; }
}