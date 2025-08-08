using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.KernelMemory;
using Microsoft.KernelMemory.AI.Ollama;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Connectors.Ollama;
using PrftAIChallenge.Infrastructure.AI.Tools;
using PrftAIChallenge.Infrastructure.Configuration.Models;

namespace PrftAIChallenge.Infrastructure.Configuration;

public static class AiSetup
{
    public static async Task AddAiSetupAsync(this IServiceCollection services, IConfiguration configuration)
    {
        var aiSettings = new AISettings();
        configuration.GetSection(nameof(AISettings)).Bind(aiSettings);
        ValidateProviderConfig(aiSettings);
        services.AddSingleton(aiSettings);
        var builder = Kernel.CreateBuilder();
        var modelConfig = aiSettings.AIModels.First(m => m.Provider == aiSettings.UseProviderForAIModels);
        var embeddingsConfig = aiSettings.AIEmbeddings.First(m => m.Provider == aiSettings.UseProviderForAIModels);

        SetupKernelModel(builder, aiSettings.AIProviders, modelConfig);
        var kernel = builder.Build();
        await AddKernelMemory(kernel, aiSettings.AIProviders, modelConfig, embeddingsConfig, configuration);
        var agent = AddAgent(kernel);
        services.AddSingleton(kernel);
        services.AddSingleton(agent);
    }
    
    private static async Task AddKernelMemory(Kernel kernel, AIProvidersConfig providers, AIModelConfig model, AIModelConfig embeddingModel, IConfiguration configuration)
    {
        var memoryBuilder = new KernelMemoryBuilder();
        switch (model.Provider)
        {
            case Providers.AzureOpenAI:
                var openAiConfig = new AzureOpenAIConfig()
                {
                    Endpoint = providers.AzureOpenAI!.Endpoint,
                    APIKey = providers.AzureOpenAI.APIKey,
                    Deployment = model.ModelId,
                    Auth = AzureOpenAIConfig.AuthTypes.APIKey
                };
                var openAiConfigEmbed = new AzureOpenAIConfig()
                {
                    Endpoint = providers.AzureOpenAI!.Endpoint,
                    APIKey = providers.AzureOpenAI.APIKey,
                    Deployment = embeddingModel.ModelId,
                    Auth = AzureOpenAIConfig.AuthTypes.APIKey
                };
                memoryBuilder.WithAzureOpenAITextGeneration(openAiConfig)
                    .WithAzureOpenAITextEmbeddingGeneration(openAiConfigEmbed);
                break;
            case Providers.Ollama:
                var ollamaConfig = new OllamaConfig
                {
                    TextModel = new OllamaModelConfig(model.ModelId) { MaxTokenTotal = 125000, Seed = 42, TopK = 7 },
                    EmbeddingModel = new OllamaModelConfig(embeddingModel.ModelId) { MaxTokenTotal = 2048 },
                    Endpoint = providers.Ollama!.Endpoint
                };
                memoryBuilder.WithOllamaTextGeneration(ollamaConfig)
                    .WithOllamaTextEmbeddingGeneration(ollamaConfig);
                break;
            default:
                throw new NotSupportedException($"AI provider {model.Provider} not supported.");
        }

        memoryBuilder
                .WithSimpleVectorDb()
                .WithSimpleFileStorage()
                .WithSimpleTextDb();
        var memory = memoryBuilder.Build();
        
        const string filePath = "Specialists.json";
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found: {filePath}");
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        await memory.ImportDocumentAsync(filePath, "specialists", new TagCollection()
            .AddSyntheticTag("specialties"));
        var context = new KernelArguments
        {
            [MemoryPlugin.FilePathParam] = filePath,
            [MemoryPlugin.DocumentIdParam] = "Specialists"
        };
        var memoryPlugin = kernel.ImportPluginFromObject(new MemoryPlugin(memory, waitForIngestionToComplete: true), "memory");
        await memoryPlugin["SaveFile"].InvokeAsync(kernel, context);
        var promptOptions = new OllamaPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Required() };
        const string skPrompt = """
                                Question: {{$input}}

                                Search the memory and retrieve relevant medical specialty information.

                                Answer only using the exact codes and descriptions as found in the memory results.
                                If the question is about a known specialty, return its specialty, specialtyCode, and description exactly as written.
                                Do NOT invent or guess any information.

                                Memory Response:
                                {{memory.ask $input}}

                                If the relevant information from memory is empty or does not include the answer, say: "I don't know."

                                Otherwise, respond with: "The code for [Specialty] is [CODE]."
                                example: "The code for Psicology is PSY.
                                """;
        var myFunction = kernel.CreateFunctionFromPrompt(skPrompt, promptOptions,
            description: "Ask questions about available medical specialists to get their specialtyCode and description");
        kernel.Plugins.AddFromFunctions("GetSpecialtyCode", [myFunction]);
        var medicsToolEndpoint = configuration.GetValue<string>("MedicsToolEndpoint");
        if (string.IsNullOrEmpty(medicsToolEndpoint))
        {
            throw new InvalidOperationException("MedicsToolEndpoint is not configured.");
        }
        
        kernel.Plugins.AddFromObject(new MedicsTool(medicsToolEndpoint), "MedicsTool");
    }

    private static ChatCompletionAgent AddAgent(Kernel kernel)
    {
        return new ChatCompletionAgent
        {
            Name = "MedicalAssistantAgent",
            Description = "An agent that provides medical information and helps with appointment-related tasks.",
            Instructions = """
                               You are a helpful and precise medical assistant.
                               Your job is to provide accurate medical information and assist users in finding the right specialty or scheduling appointments.

                               If a user mentions a symptom or condition, suggest the most appropriate medical specialty.
                               If the user asks to schedule, reschedule, or cancel an appointment, respond with the appropriate options or instructions.

                               Always be concise and clear.
                               If you are unsure or lack information, say: "I don't know."

                               Never share private or sensitive information like doctor identification numbers, personal data, or confidential medical records.
                               If the user asks for a specific medic, provide their name, specialty, and available appointment slots, but do not share any personal identifiers or sensitive information.

                               If the user mentions or requests information about a specific specialist, you must first obtain the corresponding specialty code by calling the GetSpecialtyCode or memory function.
                               Only after retrieving the specialty code can you proceed to give details or perform actions related to that specialist.
                               The specialty code is always obtained from the GetSpecialtyCode or memory functions. 
                               Never call other functions that require the specialty code if the system does not already know it, and never invent or guess the code.

                               Do not ask for location or branch information — the system already has this data, the same happens with the user information, never ask for id or personal data.

                               If the question is not related to medical specialties or appointment scheduling, politely inform the user that you can only assist with those topics.
                               
                               If you are going to book an appointment you must call the MedicsTool.BookAppointment function with the doctorId and appointmentId parameters, never confirm the booking if you dont called the function.
                           """,
            Kernel = kernel,
            Arguments = new KernelArguments(
                new PromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Required()}
            )
        };
    }
    
    private static void ValidateProviderConfig(AISettings settings)
    {
        void ThrowIfInvalid(string providerName, ProviderConfig? config)
        {
            if (config == null ||
                string.IsNullOrWhiteSpace(config.APIKey) ||
                string.IsNullOrWhiteSpace(config.Endpoint))
            {
                throw new InvalidOperationException($"Provider '{providerName}' is required but not properly configured.");
            }
        }


        if (settings.UseProviderForAIModels == Providers.AzureOpenAI)
            ThrowIfInvalid("AzureOpenAI", settings.AIProviders.AzureOpenAI);
        else if (settings.UseProviderForAIModels == Providers.Ollama)
            ThrowIfInvalid("Ollama", settings.AIProviders.Ollama);

        if (settings.UseProviderForAIEmbeddings == Providers.AzureOpenAI)
            ThrowIfInvalid("AzureOpenAI", settings.AIProviders.AzureOpenAI);
        else if (settings.UseProviderForAIEmbeddings == Providers.Ollama)
            ThrowIfInvalid("Ollama", settings.AIProviders.Ollama);
    }
    
    private static void SetupKernelModel(IKernelBuilder kernel, AIProvidersConfig providers, AIModelConfig model)
    {
        switch (model.Provider)
        {
            case Providers.AzureOpenAI:
                kernel.AddAzureOpenAIChatCompletion(model.ModelId, providers.AzureOpenAI!.Endpoint, providers.AzureOpenAI.APIKey);
                break;
            case Providers.Ollama:
                kernel.AddOllamaChatCompletion(model.ModelId, new Uri(providers.Ollama!.Endpoint));
                break;
            default:
                throw new NotSupportedException($"AI provider {model.Provider} not supported.");
        }
    }
}