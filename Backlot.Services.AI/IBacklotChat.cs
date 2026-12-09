namespace Backlot.Services.AI;

/// <summary>
/// Answers questions about the data of a Backlot API, as the signed-in user, by letting a chat model
/// use the read-only tools of the Backlot MCP endpoint.
/// </summary>
public interface IBacklotChat
{
    /// <summary>False when no chat model is configured (see <see cref="BacklotAIOptions"/>).</summary>
    bool IsConfigured { get; }

    /// <summary>
    /// Asks <paramref name="question"/> in the context of the earlier <paramref name="history"/>.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">The Backlot API rejected the signed-in user's credential.</exception>
    Task<BacklotChatReply> AskAsync(
        IReadOnlyList<BacklotChatMessage> history,
        string question,
        CancellationToken cancellationToken = default);
}

/// <summary>One message of a conversation.</summary>
/// <param name="FromUser">True for the user's question, false for the assistant's answer.</param>
/// <param name="Text">The message text.</param>
public sealed record BacklotChatMessage(bool FromUser, string Text);

/// <summary>The answer to a question.</summary>
/// <param name="Text">The assistant's answer.</param>
/// <param name="ToolCalls">The MCP tools the model called to find the answer, in call order, e.g. <c>find(role: Person)</c>.</param>
public sealed record BacklotChatReply(string Text, IReadOnlyList<string> ToolCalls);
