// See https://aka.ms/new-console-template for more information

using Microsoft.KernelMemory;
using Microsoft.KernelMemory.AI.Ollama;
using Microsoft.KernelMemory.Configuration;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Ollama;
using MongoDB.Bson;
using PrftAIChallenge.Infrastructure.AI.Tools;

Console.WriteLine("Hello, World!");

var builder = Kernel.CreateBuilder();
builder.AddOllamaChatCompletion(
    "qwen2.5:7b",
    new Uri("http://localhost:11434")
);

builder.AddOllamaEmbeddingGenerator(
    "nomic-embed-text:latest",
    new Uri("http://localhost:11434")
);

var kernel = builder.Build();

var ollamaConfig = new OllamaConfig
{
    TextModel = new OllamaModelConfig("qwen2.5:7b") { MaxTokenTotal = 125000, Seed = 42, TopK = 7 },
    EmbeddingModel = new OllamaModelConfig("nomic-embed-text:latest") { MaxTokenTotal = 2048 },
    Endpoint = "http://localhost:11434/"
};

var memoryBuilder = new KernelMemoryBuilder()
    .WithOllamaTextGeneration(ollamaConfig)
    .WithOllamaTextEmbeddingGeneration(ollamaConfig)
    .WithSimpleVectorDb()
    .WithSimpleFileStorage()
    .WithSimpleTextDb()
    /*.WithSearchClientConfig(new SearchClientConfig
    {
        AnswerTokens = 4096
    })
    .WithCustomTextPartitioningOptions(new TextPartitioningOptions
    {
        MaxTokensPerParagraph = 20,
        OverlappingTokens = 10
    })*/;
var memory = memoryBuilder.Build();
const string filePath = "H:\\Documents\\GitHub\\PrftAIChallenge\\PrftAIChallenge.Console\\Specialists.json";
if (!File.Exists(filePath))
{
    Console.WriteLine($"File not found: {filePath}");
    return;
}

var memoryPlugin = kernel.ImportPluginFromObject(new MemoryPlugin(memory, waitForIngestionToComplete: true), "memory");
await memory.ImportDocumentAsync(filePath, "specialists", new TagCollection()
    .AddSyntheticTag("specialties"));
var context = new KernelArguments
{
    [MemoryPlugin.FilePathParam] = filePath,
    [MemoryPlugin.DocumentIdParam] = "Specialists"
};
await memory.ImportWebPageAsync("https://raw.githubusercontent.com/microsoft/kernel-memory/main/COMMUNITY.md",
    "kernel-memory-community");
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

/*const string skPromptKm = """
                          Question to Memory: {{$input}}

                          Answer from Memory: {{memory.ask $input}}

                          If the answer is empty say 'I don't know' otherwise reply with a preview of the answer,
                          truncated to 15 words. Prefix with one emoji relevant to the content.
                          """;
var kmFunction = kernel.CreateFunctionFromPrompt(skPromptKm, promptOptions,
    description: "Ask questions about Kernel Memory library and its usage");
kernel.Plugins.AddFromFunctions("AskKernelMemory", [kmFunction]);*/
var myFunction = kernel.CreateFunctionFromPrompt(skPrompt, promptOptions,
    description: "Ask questions about available medical specialists to get their specialtyCode and description");
kernel.Plugins.AddFromFunctions("GetSpecialtyCode", [myFunction]);
kernel.Plugins.AddFromObject(new MedicsTool("http://127.0.0.1:8000"), "MedicsTool");

/*
var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();
var settings = new OllamaPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Required() };

ChatMessageContent chatResult = await chatCompletionService.GetChatMessageContentAsync("What is the discord link to join to Kernel memory discord?",
    settings, kernel);
Console.Write($"\n>>> Result: {chatResult}\n\n> ");
*/

var agent = new ChatCompletionAgent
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
                   """,

    Kernel = kernel,
    Arguments = new KernelArguments(
        new OllamaPromptExecutionSettings { FunctionChoiceBehavior = FunctionChoiceBehavior.Required(), Temperature = 0.1f}
    )
};


Console.WriteLine("---------");
Console.WriteLine("Ask a question");
Console.Write("Question: ");
var questionA = Console.ReadLine();
var thread = new ChatHistoryAgentThread();

while (true)
{
    await foreach (ChatMessageContent response in agent.InvokeAsync(new ChatMessageContent(AuthorRole.User, questionA),
                       thread)) Console.WriteLine(response.Content);
    Console.WriteLine("---------");
    Console.Write("Question: ");
    questionA = Console.ReadLine();
}

/*
Console.WriteLine("---------");
Console.WriteLine("Ask a question");
Console.Write("Question: ");
var question = Console.ReadLine();
while (true)
{
    var answer = await myFunction.InvokeAsync(kernel, question);
    Console.WriteLine("Answer: " + answer);
    Console.WriteLine("---------");
    Console.Write("Question: ");
    question = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(question))
        break;
}
*/