using System.Text.Json;
using Backlot.Authentication.Razor;
using Backlot.Services.AI;
using Microsoft.AspNetCore.Mvc;

namespace Backlot.Studio.Areas.Studio.Pages.Chat;

/// <summary>
/// Chat — ask questions about the data of the Backlot API in plain language. The question is
/// answered on the server by <see cref="IBacklotChat"/>, which lets a chat model use the read-only
/// tools of the Backlot MCP endpoint as the signed-in user, so the answer only contains data that
/// user may see. The conversation lives in the session; nothing reaches the browser but the text.
/// </summary>
public class IndexModel(IBacklotChat chat, ILogger<IndexModel> logger) : TurboEditPageModel
{
    private const string SessionKey = "Backlot.Studio.Chat";

    // Upper bound for what the session keeps; the model gets fewer (BacklotAI:MaxHistoryMessages).
    private const int MaxStoredMessages = 50;

    private const int MaxQuestionLength = 2_000;

    /// <summary>One rendered message of the conversation.</summary>
    /// <param name="FromUser">True for the user's question.</param>
    /// <param name="Text">The message text, rendered as plain text.</param>
    /// <param name="ToolCalls">The tools used to answer, shown below an answer.</param>
    /// <param name="IsError">True for a failure notice; never stored in the conversation.</param>
    public sealed record ChatEntry(bool FromUser, string Text, IReadOnlyList<string>? ToolCalls = null, bool IsError = false);

    /// <summary>Messages appended by one Turbo Stream response.</summary>
    public sealed record ChatStreamModel(IReadOnlyList<ChatEntry> Entries);

    public bool IsConfigured => chat.IsConfigured;

    public IReadOnlyList<ChatEntry> Messages { get; private set; } = [];

    [BindProperty]
    public string? Question { get; set; }

    public IActionResult OnGet()
    {
        SetUserContext();
        Messages = LoadConversation();
        return Page();
    }

    // Submitted by the chat form; answers with a Turbo Stream that appends the question and the
    // answer to the conversation and resets the form.
    public async Task<IActionResult> OnPostAskAsync(CancellationToken cancellationToken)
    {
        var question = Question?.Trim();
        if (string.IsNullOrEmpty(question) || !IsConfigured)
            return Stream([]);

        if (question.Length > MaxQuestionLength)
            return Stream([new ChatEntry(false, $"Please keep your question under {MaxQuestionLength} characters.", IsError: true)]);

        var conversation = LoadConversation().ToList();
        var asked = new ChatEntry(true, question);

        ChatEntry answer;
        try
        {
            var history = conversation.Select(m => new BacklotChatMessage(m.FromUser, m.Text)).ToList();
            var reply = await chat.AskAsync(history, question, cancellationToken);

            answer = new ChatEntry(false,
                string.IsNullOrWhiteSpace(reply.Text) ? "(no answer)" : reply.Text.Trim(),
                reply.ToolCalls);

            conversation.Add(asked);
            conversation.Add(answer);
            SaveConversation(conversation);
        }
        catch (UnauthorizedAccessException)
        {
            // The API no longer accepts the credential while the cookie is still valid. Signed out
            // first, otherwise the login page would see the cookie and send the user straight back.
            await SignOutAsync();
            Response.Headers["Turbo-Visit-Control"] = "reload";
            return TurboRedirect(Url.BacklotLogin(Request.PathBase + Request.Path));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Backlot chat failed to answer a question");
            answer = new ChatEntry(false,
                "The question could not be answered. Check that the Backlot API and the chat model are reachable, then try again.",
                IsError: true);
        }

        return Stream([asked, answer]);
    }

    public IActionResult OnPostClear()
    {
        HttpContext.Session.Remove(SessionKey);
        return TurboRedirect(Url.Page("/Chat/Index", new { area = BacklotStudioDefaults.AreaName })!);
    }

    private PartialViewResult Stream(IReadOnlyList<ChatEntry> entries)
    {
        var result = Partial("_ChatStream", new ChatStreamModel(entries));
        result.ContentType = "text/vnd.turbo-stream.html";
        return result;
    }

    private IReadOnlyList<ChatEntry> LoadConversation()
    {
        var json = HttpContext.Session.GetString(SessionKey);
        if (string.IsNullOrEmpty(json)) return [];

        try
        {
            return JsonSerializer.Deserialize<List<ChatEntry>>(json) ?? [];
        }
        catch (JsonException)
        {
            HttpContext.Session.Remove(SessionKey);
            return [];
        }
    }

    private void SaveConversation(IEnumerable<ChatEntry> conversation) =>
        HttpContext.Session.SetString(SessionKey,
            JsonSerializer.Serialize(conversation.Where(m => !m.IsError).TakeLast(MaxStoredMessages)));
}
