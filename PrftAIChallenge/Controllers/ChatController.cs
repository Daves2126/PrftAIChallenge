using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using PrftAIChallenge.Infrastructure.Cache;

namespace PrftAIChallenge.Controllers;

[ApiController]
[Route("[controller]")]
public class ChatController(ChatCompletionAgent agent, ICacheStore cacheStore) : ControllerBase
{
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> ChatAsync([FromBody] ChatRequest message, CancellationToken ctx)
    {
        var email = User.GetFirebaseEmail();
        if (string.IsNullOrEmpty(email))
        {
            return Unauthorized("email is missing.");
        }

        var activity = Activity.Current;
        activity?.AddTag("email", email);

        var agentResponse = string.Empty;
        var messages = await cacheStore.GetAsync<ChatMessageContent[]>($"{email}:chat_history", ctx) ?? [];
        var chatHistory = new ChatHistory(messages);
        var thread = new ChatHistoryAgentThread(chatHistory, id: "chat_thread");
        await foreach (ChatMessageContent response in agent.InvokeAsync(new ChatMessageContent(AuthorRole.User, message.Prompt),
                           thread, cancellationToken: ctx)) 
            agentResponse += response.Content;
        var newMessages = thread.ChatHistory;
        await cacheStore.SetAsync($"{email}:chat_history", newMessages.ToArray(), ctx);
        return Ok(agentResponse);
    }
    
    [HttpDelete]
    [Authorize]
    public async Task<IActionResult> ClearChatHistoryAsync(CancellationToken ctx)
    {
        var email = User.GetFirebaseEmail();
        if (string.IsNullOrEmpty(email))
        {
            return Unauthorized("email is missing.");
        }

        await cacheStore.RemoveAsync($"{email}:chat_history", ctx);
        return Ok();
    }
}