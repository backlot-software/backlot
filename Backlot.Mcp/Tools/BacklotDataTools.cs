using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using Backlot.Core;
using Backlot.Core.Abstraction.Actors;
using Backlot.Core.DependencyInjection;
using Backlot.Core.Exceptions;
using Backlot.Core.Json;
using Backlot.Core.Json.Serialization.Newtonsoft;
using Backlot.Core.Services;
using Backlot.Defaults.Roles;
using Backlot.Defaults.Scenarios.Configuration;
using Backlot.Defaults.Scenarios.Configuration.Models;
using Backlot.Defaults.Scenarios.Persistance;
using Backlot.Defaults.Scenarios.Query;
using Backlot.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using Newtonsoft.Json.Linq;

namespace Backlot.Mcp.Tools;

/// <summary>
/// The read-only MCP tools over a Backlot API. Each tool plays one of the default scenarios
/// (<see cref="Find"/>, <see cref="Detail"/>, <see cref="Relations"/>, <see cref="Revisions"/>,
/// <see cref="Scenarios"/>, <see cref="ScenarioSchemas"/>, <see cref="Roles"/>) as the caller, so
/// the scenario's access list decides what the caller may see. No tool plays any other scenario:
/// the chat can read data and explain the API, it cannot change anything.
/// </summary>
[McpServerToolType]
public sealed class BacklotDataTools(
    IHttpContextAccessor httpContextAccessor,
    BacklotMcpOptions options,
    ILogger<BacklotDataTools> logger)
{
    /// <summary>One search condition of the <c>find</c> tool.</summary>
    /// <param name="Field">Field (property) name of the role, e.g. <c>Name</c>.</param>
    /// <param name="Condition">eq (equals), ct (contains), lt (less than) or gt (greater than).</param>
    /// <param name="Value">Value to compare with: a string, number or ISO 8601 date.</param>
    public sealed record FindCriterion(
        [property: Description("Field (property) name of the role, e.g. 'Name'.")] string Field,
        [property: Description("eq = equals, ct = contains, lt = less than, gt = greater than.")] string Condition,
        [property: Description("Value to compare with: a string, number or ISO 8601 date.")] JsonElement Value);

    [McpServerTool(Name = "roles", Title = "Role types", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the role types (kinds of records) the caller can work with, including their fields and field types. Call this first to learn which role names and field names 'find' accepts.")]
    public Task<string> RolesAsync() =>
        PlayDirector(nameof(Roles));

    [McpServerTool(Name = "scenarios", Title = "Scenarios", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the scenarios (use cases) of the application: their name, roles, result type, tags and HTTP endpoints. Use it to explain what the application can do or which scenario produced certain data.")]
    public Task<string> ScenariosAsync() =>
        PlayDirector(nameof(Scenarios));

    [McpServerTool(Name = "schema", Title = "Scenario schema", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Shows the request and response JSON of a scenario by example, to explain what data a scenario takes and returns.")]
    public Task<string> SchemaAsync(
        [Description("Scenario name as returned by 'scenarios'. Leave empty to describe every scenario (large).")] string? scenario = null) =>
        Run(async () =>
        {
            var all = (IEnumerable<ScenarioSchemaResultItem>)await PlayAsDirector(nameof(ScenarioSchemas));
            if (string.IsNullOrWhiteSpace(scenario)) return all;

            var matches = all
                .Where(s => string.Equals(s.Scenario, scenario.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();

            return matches.Count > 0
                ? matches
                : throw new NotFoundException($"Scenario '{scenario}' not found. Use the 'scenarios' tool for the available names.");
        });

    [McpServerTool(Name = "find", Title = "Find roles", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Searches the persisted roles (records) of one role type. Criteria on the same field are OR-ed (lt/gt on one field form a range), criteria on different fields are AND-ed. Returns one page of results plus the total count, so the total answers 'how many' questions without paging through everything.")]
    public Task<string> FindAsync(
        [Description("Role type name as returned by 'roles', e.g. 'Person'. Use 'Persist' to search every persisted role.")] string role,
        [Description("Optional search conditions.")] FindCriterion[]? criteria = null,
        [Description("1-based page number.")] int page = 1,
        [Description("Results per page (capped by the server).")] int pageSize = 10,
        [Description("Optional field name to order the results by.")] string? orderBy = null,
        [Description("Optional: only roles last modified on or after this ISO 8601 date.")] DateTimeOffset? from = null,
        [Description("Optional: only roles last modified on or before this ISO 8601 date.")] DateTimeOffset? till = null) =>
        Run(async () =>
        {
            if (string.IsNullOrWhiteSpace(role))
                throw new BadRequestException("A role type name is required. Use the 'roles' tool for the available names.");

            if (!Loader.TryGetRoleByName(role.Trim(), out _))
                throw new NotFoundException($"Role type '{role}' not found. Use the 'roles' tool for the available names.");

            var query = new JObject
            {
                [nameof(ISimpleQuery.For)] = role.Trim(),
                [nameof(ISimpleQuery.Page)] = Math.Max(1, page),
                [nameof(ISimpleQuery.PageSize)] = Math.Clamp(pageSize, 1, Math.Max(1, options.MaxPageSize))
            };

            // Optional parts are left out rather than sent empty, as the Studio does: a repository
            // may treat "no criteria" differently from "an empty list of criteria".
            if (criteria is { Length: > 0 })
                query[nameof(ISimpleQuery.Criteria)] = new JArray(criteria.Select(c => new JObject
                {
                    [nameof(Criteria.Field)] = c.Field,
                    [nameof(Criteria.Condition)] = c.Condition,
                    [nameof(Criteria.Value)] = ToToken(c.Value)
                }));

            if (!string.IsNullOrWhiteSpace(orderBy)) query[nameof(ISimpleQuery.OrderBy)] = orderBy;
            if (from is not null) query[nameof(ISimpleQuery.From)] = from.Value;
            if (till is not null) query[nameof(ISimpleQuery.Till)] = till.Value;

            return await Play(query.ToString().PresentsType(typeof(ISimpleQuery)), nameof(Find));
        });

    [McpServerTool(Name = "detail", Title = "Role detail", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Gets one persisted role by its uid, together with the roles it is related to.")]
    public Task<string> DetailAsync(
        [Description("The uid of the role.")] string uid) =>
        Run(() => Play(Seek(uid), nameof(Detail)));

    [McpServerTool(Name = "relations", Title = "Role relations", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the references (uid and description) of the roles related to one persisted role.")]
    public Task<string> RelationsAsync(
        [Description("The uid of the role.")] string uid) =>
        Run(() =>
        {
            var repository = ServiceLocator.Get<IPersistedRoleRepository>();
            if (string.IsNullOrWhiteSpace(uid) || !repository.TryGet(uid.Trim(), typeof(IPersist), out var persisted))
                throw new NotFoundException($"Role with uid '{uid}' not found.");

            return Play(persisted, nameof(Relations));
        });

    [McpServerTool(Name = "revisions", Title = "Role revisions", ReadOnly = true, Idempotent = true, OpenWorld = false)]
    [Description("Lists the change history (revisions) of one persisted role. Usually restricted to administrators.")]
    public Task<string> RevisionsAsync(
        [Description("The uid of the role.")] string uid) =>
        Run(() => Play(Seek(uid), nameof(Revisions)));

    private static IRole Seek(string uid)
    {
        if (string.IsNullOrWhiteSpace(uid))
            throw new BadRequestException("A uid is required.");

        return new JObject { [nameof(ISeekBase.For)] = uid.Trim() }.ToString().PresentsType(typeof(ISeekBase));
    }

    /// <summary>
    /// Drops the <c>__Permission</c> blocks (permission flags and their encrypted seal) from a result:
    /// they mean nothing to a language model and only cost context. The data itself is untouched.
    /// </summary>
    internal static string WithoutPermissions(string json)
    {
        JToken token;
        try
        {
            // Dates and decimals are kept exactly as serialized, not re-parsed and re-formatted.
            using var reader = new Newtonsoft.Json.JsonTextReader(new StringReader(json))
            {
                DateParseHandling = Newtonsoft.Json.DateParseHandling.None,
                FloatParseHandling = Newtonsoft.Json.FloatParseHandling.Decimal
            };
            token = JToken.Load(reader);
        }
        catch (Newtonsoft.Json.JsonReaderException)
        {
            return json; // not JSON (e.g. a plain string result), nothing to strip
        }

        if (token is not JContainer container) return json;

        foreach (var property in container.Descendants().OfType<JProperty>()
                     .Where(p => p.Name == Meta.__Permission).ToList())
            property.Remove();

        return token.ToString(Newtonsoft.Json.Formatting.None);
    }

    private static JToken ToToken(JsonElement value) =>
        value.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null
            ? JValue.CreateNull()
            : JToken.Parse(value.GetRawText());

    private Task<string> PlayDirector(string scenario) =>
        Run(() => PlayAsDirector(scenario));

    private static Task<object> PlayAsDirector(string scenario) =>
        Play(ServiceLocator.Get<IDirector>(), scenario);

    private static Task<object> Play(IRole role, string scenario) =>
        new[] { role }.PlayAuthAsync(scenario);

    /// <summary>
    /// Runs a tool inside the Backlot request scope and turns its result into (size-capped) JSON.
    /// Failures become <see cref="McpException"/>s, whose message is returned to the model as a tool
    /// error, so it can correct its call or tell the user it is not allowed.
    /// </summary>
    private async Task<string> Run(Func<Task<object>> tool)
    {
        // The Backlot middleware swapped HttpContext.RequestServices for the request's Autofac scope;
        // re-applied here in case the MCP transport continued on a flow that lost the AsyncLocal.
        if (httpContextAccessor.HttpContext?.RequestServices is { } requestServices)
            ServiceLocator.Configure(requestServices);

        try
        {
            var json = WithoutPermissions((await tool()).ToJson(Strategy.SerializeForInteraction));

            return json.Length <= options.MaxResultLength
                ? json
                : json[..options.MaxResultLength] +
                  $"\n... [truncated: the result was {json.Length} characters, the limit is {options.MaxResultLength}. Narrow the query, e.g. with criteria or a smaller page size.]";
        }
        catch (Exception exception)
        {
            var ex = exception is TargetInvocationException { InnerException: { } inner } ? inner : exception;

            switch (ex)
            {
                case UnauthorizedAccessException or PermissionControlException:
                    logger.LogWarning(ex, "MCP tool call denied");
                    throw new McpException("Not authorized: the signed-in user has no access to this data.");
                case NotFoundException or BadRequestException or ArgumentException or ValidationException:
                    throw new McpException(ex.Message);
                default:
                    var id = Guid.NewGuid().ToString("N");
                    logger.LogError(ex, "{ExcId}: MCP tool call failed", id);
                    throw new McpException($"The tool failed with an unexpected error, logged with ID: {id}.");
            }
        }
    }
}
