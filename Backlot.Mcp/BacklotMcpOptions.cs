namespace Backlot.Mcp;

/// <summary>
/// Configuration of the Backlot MCP endpoint, bound from the <c>BacklotMcp</c> configuration section.
/// </summary>
public sealed class BacklotMcpOptions
{
    /// <summary>Configuration section bound by <see cref="BacklotMcpExtensions.AddBacklotMcp"/>.</summary>
    public const string SectionName = "BacklotMcp";

    /// <summary>
    /// Route the MCP Streamable HTTP endpoint is mapped on. Kept under <c>api/</c> so it shares the
    /// Backlot API's base address and authentication.
    /// </summary>
    public string Path { get; set; } = "api/mcp";

    /// <summary>
    /// Maximum number of characters a single tool result may contain. Longer results are cut off
    /// with a notice, so one broad query cannot flood the context window of the calling model.
    /// </summary>
    public int MaxResultLength { get; set; } = 40_000;

    /// <summary>
    /// Upper bound for the page size of the <c>find</c> tool, whatever the caller asks for.
    /// </summary>
    public int MaxPageSize { get; set; } = 50;
}
