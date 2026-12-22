namespace Backlot.Services.AI;

/// <summary>
/// Configuration of the Backlot chat, bound from the <c>BacklotAI</c> configuration section.
/// </summary>
/// <remarks>
/// Works with any OpenAI-compatible chat completions API: OpenAI itself
/// (<c>https://api.openai.com/v1</c>), Azure OpenAI's v1 endpoint, Ollama, LM Studio, vLLM,
/// OpenRouter, etc. Keep the
/// <see cref="ApiKey"/> out of source control, e.g. in user secrets or an environment variable
/// (<c>BacklotAI__ApiKey</c>).
/// </remarks>
public sealed class BacklotAIOptions
{
    /// <summary>Configuration section bound by <see cref="BacklotAIExtensions.AddBacklotAI"/>.</summary>
    public const string SectionName = "BacklotAI";

    /// <summary>
    /// Base address of the OpenAI-compatible API, e.g. <c>http://localhost:11434/v1</c> for Ollama or
    /// <c>https://api.openai.com/v1</c> for OpenAI itself. Backlot Studio only loads its chat when
    /// this is configured.
    /// </summary>
    public string? Endpoint { get; set; }

    /// <summary>API key of the chat model provider. May stay empty for a local provider that needs none.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The model (or Azure deployment) name, e.g. <c>gpt-4.1-mini</c> or <c>llama3.1</c>. Required.</summary>
    public string? Model { get; set; }

    /// <summary>
    /// Path of the Backlot MCP endpoint, relative to the Backlot API address (<c>BacklotSignIn:BaseUrl</c>).
    /// </summary>
    public string McpPath { get; set; } = "api/mcp";

    /// <summary>Maximum number of model round trips with tool calls for one question.</summary>
    public int MaxToolIterations { get; set; } = 8;

    /// <summary>Number of earlier messages of the conversation sent along with a new question.</summary>
    public int MaxHistoryMessages { get; set; } = 20;

    /// <summary>
    /// Optional extra instructions appended to the built-in system prompt, e.g. to explain the
    /// application's domain or vocabulary to the model.
    /// </summary>
    public string? Instructions { get; set; }

    /// <summary>True when enough is configured to talk to a chat model.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Model) &&
        (!string.IsNullOrWhiteSpace(ApiKey) || !string.IsNullOrWhiteSpace(Endpoint));
}
