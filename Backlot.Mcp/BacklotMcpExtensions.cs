using Backlot.Mcp.Tools;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Backlot.Mcp;

/// <summary>
/// Exposes the data of a Backlot API to Model Context Protocol (MCP) clients, such as the Backlot
/// Studio chat or any other MCP capable agent:
/// <code>
/// builder.Services.AddBacklotMcp(builder.Configuration);
/// ...
/// app.MapBacklotMcp();
/// </code>
/// </summary>
/// <remarks>
/// Every tool is read-only and plays an existing Backlot scenario through
/// <see cref="Backlot.Http.RoleExtensions.PlayAuthAsync"/>, so the caller is authenticated by the
/// Backlot middleware (the <c>Authorization</c> header) and authorized by each scenario's own
/// access list, exactly as on <c>api/role/{role}/{scenario}</c>.
/// </remarks>
public static class BacklotMcpExtensions
{
    /// <summary>
    /// Registers the MCP server, its Streamable HTTP transport and the Backlot data tools.
    /// </summary>
    public static IServiceCollection AddBacklotMcp(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        Action<BacklotMcpOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new BacklotMcpOptions();
        configuration?.GetSection(BacklotMcpOptions.SectionName).Bind(options);
        configure?.Invoke(options);

        services.AddSingleton(options);
        services.AddHttpContextAccessor();

        services.AddMcpServer(server =>
            {
                server.ServerInfo = new() { Name = "backlot", Version = typeof(BacklotMcpExtensions).Assembly.GetName().Version?.ToString() ?? "0.0.0" };
                server.ServerInstructions =
                    "Read-only access to the data of a Backlot application. Data is stored as persisted roles " +
                    "(records identified by a uid). Use 'roles' to learn which role types and fields exist, " +
                    "'find' to search roles of a type, 'detail' for one role with its related roles, " +
                    "'relations' and 'revisions' for its links and history, and 'scenarios'/'schema' to " +
                    "explain what the application can do. Only data the caller is allowed to see is returned.";
            })
            // Stateless: every JSON-RPC call is its own HTTP request, so each tool call runs inside the
            // Backlot request pipeline (Autofac scope, user context) of the request that carried it.
            .WithHttpTransport(transport => transport.Stateless = true)
            .WithTools<BacklotDataTools>();

        return services;
    }

    /// <summary>
    /// Maps the MCP Streamable HTTP endpoint on <see cref="BacklotMcpOptions.Path"/> (default <c>api/mcp</c>).
    /// </summary>
    public static IEndpointConventionBuilder MapBacklotMcp(this IEndpointRouteBuilder endpoints, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetService<BacklotMcpOptions>()
            ?? throw new InvalidOperationException(
                $"{nameof(AddBacklotMcp)}() must be called on the service collection before {nameof(MapBacklotMcp)}().");

        return endpoints.MapMcp(path ?? options.Path);
    }
}
