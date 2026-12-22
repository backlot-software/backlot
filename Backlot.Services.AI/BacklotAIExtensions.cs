using System.ClientModel;
using Backlot.Authentication.Razor.Implementation;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using OpenAI;
// ReSharper disable InconsistentNaming

namespace Backlot.Services.AI;

/// <summary>
/// Registers the Backlot chat (<see cref="IBacklotChat"/>):
/// <code>
/// builder.Services.AddBacklotAI(builder.Configuration);
/// </code>
/// Backlot Studio calls this itself. Requires the Backlot sign-in (<c>AddBacklotSignIn</c>), whose
/// API address and session credential are used to reach the MCP endpoint.
/// </summary>
public static class BacklotAIExtensions
{
    /// <summary>
    /// Service key of the <see cref="IChatClient"/> the chat uses. By default an OpenAI-compatible
    /// client built from <see cref="BacklotAIOptions"/>; register your own keyed
    /// <see cref="IChatClient"/> under this key before calling <see cref="AddBacklotAI"/> to use any
    /// other Microsoft.Extensions.AI provider.
    /// </summary>
    public const string ChatClientKey = "Backlot.AI";

    /// <summary>Name of the <see cref="HttpClient"/> that calls the Backlot MCP endpoint.</summary>
    public const string McpHttpClientName = "Backlot.Mcp";

    /// <summary>
    /// Registers <see cref="IBacklotChat"/>, binding the <c>BacklotAI</c> configuration section first;
    /// <paramref name="configure"/> then overrides whatever configuration supplied. Safe to call more
    /// than once: later calls only apply their configuration to the options of the first call.
    /// </summary>
    public static IServiceCollection AddBacklotAI(
        this IServiceCollection services,
        IConfiguration? configuration = null,
        Action<BacklotAIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (services.FirstOrDefault(d => d.ServiceType == typeof(BacklotAIOptions))
                ?.ImplementationInstance is BacklotAIOptions existing)
        {
            configuration?.GetSection(BacklotAIOptions.SectionName).Bind(existing);
            configure?.Invoke(existing);
            return services;
        }

        var options = new BacklotAIOptions();
        configuration?.GetSection(BacklotAIOptions.SectionName).Bind(options);
        configure?.Invoke(options);
        services.AddSingleton(options);

        services.AddHttpContextAccessor();
        services.TryAddTransient<AuthHeaderHandler>();

        // The base address is set per call from BacklotSignInOptions, so it may still change after this call.
        services.AddHttpClient(McpHttpClientName)
            .AddHttpMessageHandler<AuthHeaderHandler>();

        services.TryAddKeyedSingleton<IChatClient>(ChatClientKey, (provider, _) =>
            CreateOpenAICompatibleClient(
                provider.GetRequiredService<BacklotAIOptions>(),
                provider.GetService<ILoggerFactory>()));

        services.TryAddScoped<IBacklotChat, BacklotChat>();

        return services;
    }

    /// <summary>
    /// An OpenAI-compatible chat client that runs the tool calls the model asks for. When the chat is
    /// not configured a client is still returned (so the service graph resolves) but it is never used:
    /// <see cref="IBacklotChat.IsConfigured"/> is checked first.
    /// </summary>
    private static IChatClient CreateOpenAICompatibleClient(BacklotAIOptions options, ILoggerFactory? loggerFactory)
    {
        var clientOptions = new OpenAIClientOptions();
        if (!string.IsNullOrWhiteSpace(options.Endpoint))
            clientOptions.Endpoint = new Uri(options.Endpoint);

        // A local provider (Ollama, LM Studio) takes no key, but the OpenAI client requires one.
        var key = string.IsNullOrWhiteSpace(options.ApiKey) ? "no-key" : options.ApiKey;
        var model = string.IsNullOrWhiteSpace(options.Model) ? "unconfigured" : options.Model;

        return new OpenAI.Chat.ChatClient(model, new ApiKeyCredential(key), clientOptions)
            .AsIChatClient()
            .AsBuilder()
            .UseFunctionInvocation(loggerFactory, invocation =>
            {
                invocation.MaximumIterationsPerRequest = Math.Max(1, options.MaxToolIterations);
                // Tool errors (e.g. "Not authorized", "Role type not found") reach the model, so it can
                // correct itself or explain the problem; they never carry stack traces from the server.
                invocation.IncludeDetailedErrors = true;
            })
            .Build();
    }
}
