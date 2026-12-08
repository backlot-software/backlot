using System.Text.Json;
using Backlot.Authentication.Razor;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

namespace Backlot.Services.AI;

/// <summary>
/// Default <see cref="IBacklotChat"/>: connects to the Backlot MCP endpoint over HTTP as the signed-in
/// user (the <c>AuthHeaderHandler</c> adds the session's credential) and hands its tools to the
/// chat model registered under <see cref="BacklotAIExtensions.ChatClientKey"/>.
/// </summary>
/// <remarks>
/// A new MCP connection is opened per question: the credential belongs to the current request's
/// session, and the MCP endpoint is stateless, so there is nothing worth keeping between questions.
/// </remarks>
internal sealed class BacklotChat(
    [FromKeyedServices(BacklotAIExtensions.ChatClientKey)] IChatClient chatClient,
    IHttpClientFactory httpClientFactory,
    BacklotAIOptions options,
    BacklotSignInOptions signInOptions,
    ILoggerFactory loggerFactory) : IBacklotChat
{
    private const string SystemPrompt =
        """
        You are the assistant of Backlot Studio, the management UI of an application built with the
        Backlot framework. You answer questions about the application's data and what it can do.

        How the data is organised:
        - Records are "roles" of a role type (e.g. Person, Order). Persisted roles have a unique 'Uid'
          and a 'LastModified' date, and can be related to other roles.
        - "Scenarios" are the use cases of the application; they read and produce these roles.

        How to work:
        - Always use the tools to look data up; never invent records, values, counts or uids.
        - Call 'roles' first when you do not know the exact role type or field names.
        - For "how many" questions use 'find' with pageSize 1 and report its Total.
        - Keep answers short and factual. Mention the uid of records you refer to.
        - When a tool says you are not authorized, tell the user they have no access to that data.
        - You can only read data. If asked to change something, explain that the chat is read-only.
        - Answer in the language of the question. Use plain text; short lists are fine.
        """;

    public bool IsConfigured => options.IsConfigured;

    public async Task<BacklotChatReply> AskAsync(
        IReadOnlyList<BacklotChatMessage> history,
        string question,
        CancellationToken cancellationToken = default)
    {
        if (!IsConfigured)
            throw new InvalidOperationException(
                $"The Backlot chat is not configured: set '{BacklotAIOptions.SectionName}:{nameof(BacklotAIOptions.Model)}' and an API key or endpoint.");

        var baseUri = signInOptions.BaseUri
            ?? throw new InvalidOperationException("The Backlot API address ('BacklotSignIn:BaseUrl') is not configured.");

        var httpClient = httpClientFactory.CreateClient(BacklotAIExtensions.McpHttpClientName);
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions
        {
            Name = "Backlot",
            // Trailing slash, so an API address with a path (https://host/backend) keeps that path.
            Endpoint = new Uri(new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/"), options.McpPath.TrimStart('/')),
            TransportMode = HttpTransportMode.StreamableHttp,
            // The server is stateless: it never pushes anything outside a request.
            EnableStandaloneGetStream = false
        }, httpClient, loggerFactory, ownsHttpClient: false);

        await using var mcp = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory, cancellationToken: cancellationToken);
        var tools = await mcp.ListToolsAsync(cancellationToken: cancellationToken);

        var messages = new List<ChatMessage> { new(ChatRole.System, BuildSystemPrompt()) };
        messages.AddRange(history
            .TakeLast(Math.Max(0, options.MaxHistoryMessages))
            .Select(m => new ChatMessage(m.FromUser ? ChatRole.User : ChatRole.Assistant, m.Text)));
        messages.Add(new ChatMessage(ChatRole.User, question));

        var response = await chatClient.GetResponseAsync(messages, new ChatOptions
        {
            Tools = [.. tools],
            ToolMode = ChatToolMode.Auto
        }, cancellationToken);

        var toolCalls = response.Messages
            .SelectMany(m => m.Contents.OfType<FunctionCallContent>())
            .Select(Describe)
            .ToList();

        return new BacklotChatReply(response.Text, toolCalls);
    }

    private string BuildSystemPrompt() =>
        string.IsNullOrWhiteSpace(options.Instructions)
            ? SystemPrompt
            : SystemPrompt + "\n\nAbout this application:\n" + options.Instructions;

    private static string Describe(FunctionCallContent call)
    {
        if (call.Arguments is not { Count: > 0 } arguments) return $"{call.Name}()";

        var args = string.Join(", ", arguments.Select(a => $"{a.Key}: {Format(a.Value)}"));
        return $"{call.Name}({args})";

        static string Format(object? value) => value switch
        {
            null => "null",
            string s => s,
            JsonElement { ValueKind: JsonValueKind.String } e => e.GetString() ?? string.Empty,
            JsonElement e => e.GetRawText(),
            _ => JsonSerializer.Serialize(value)
        };
    }
}
