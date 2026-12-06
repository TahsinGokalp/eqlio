using Eqlio.Api.Accounts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Eqlio.Api;

/// <summary>The OpenAPI description served at <c>/openapi/v1.json</c>.</summary>
public static class ApiDocumentation
{
    public const string DocumentPath = "/openapi/v1.json";

    private const string BearerScheme = "bearer";
    private const string CookieScheme = "session";

    public static IServiceCollection AddEqlioOpenApi(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer((document, _, _) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Eqlio API",
                    Version = "v1",
                    Description =
                        "Send a personal API token as `Authorization: Bearer <token>`; create one under API access in the web interface. " +
                        "Requests signed with a token need no request token (`X-XSRF-TOKEN`). A token may expire, and a read-only token is refused " +
                        "with 403 on every request but GET and HEAD. Errors are problem details (RFC 9457).",
                    License = new OpenApiLicense { Name = "AGPL-3.0-only", Identifier = "AGPL-3.0-only" },
                };

                // Relative to the description itself, so it stays right behind a reverse proxy.
                document.Servers = [new OpenApiServer { Url = "/", Description = "This installation" }];

                document.Tags = new HashSet<OpenApiTag>(
                    TagDescriptions.Select(tag => new OpenApiTag { Name = tag.Key, Description = tag.Value }));

                document.Components ??= new OpenApiComponents();
                document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>
                {
                    [BearerScheme] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        Description = "A personal API token.",
                    },
                    [CookieScheme] = new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.ApiKey,
                        In = ParameterLocation.Cookie,
                        Name = AccountServices.SessionCookieName,
                        Description = "The session cookie of the web interface. Changes also need the X-XSRF-TOKEN header.",
                    },
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, _) =>
            {
                var metadata = context.Description.ActionDescriptor.EndpointMetadata;
                var anonymous = metadata.OfType<IAllowAnonymous>().Any();
                var authorized = !anonymous && metadata.OfType<IAuthorizeData>().Any();

                if (authorized)
                {
                    operation.Security =
                    [
                        new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(BearerScheme, context.Document)] = [] },
                        new OpenApiSecurityRequirement { [new OpenApiSecuritySchemeReference(CookieScheme, context.Document)] = [] },
                    ];
                    AddProblem(operation, context, StatusCodes.Status401Unauthorized, "Not signed in, or the API token is unknown, expired or revoked.");
                    AddProblem(operation, context, StatusCodes.Status429TooManyRequests, "Too many requests with this API token; see Retry-After.");
                }

                else
                {
                    // No credentials needed: an empty requirement.
                    operation.Security = [new OpenApiSecurityRequirement()];
                    // An API token sent along still counts against its request limit.
                    AddProblem(operation, context, StatusCodes.Status429TooManyRequests, "Too many requests with the API token sent along; see Retry-After.");
                }

                var method = context.Description.HttpMethod;
                operation.OperationId ??= OperationId(method, context.Description.RelativePath);
                if (authorized && method is not ("GET" or "HEAD"))
                {
                    AddProblem(operation, context, StatusCodes.Status400BadRequest, "The request token is missing or invalid (session only), or the request is invalid.");
                    AddProblem(operation, context, StatusCodes.Status403Forbidden, "The API token is read-only.");
                }

                return Task.CompletedTask;
            });
        });

    private static readonly Dictionary<string, string> TagDescriptions = new()
    {
        ["Account"] = "Session state, first-run setup, sign-in and password",
        ["API tokens"] = "Personal API tokens with an optional expiry and a read-only or read-write scope; managed from a signed-in session only",
        ["Projects"] = "Websites and their scan settings",
        ["Scans"] = "Queued, running and finished scans with their pages and screenshots",
        ["Issues"] = "Issues found by scans: lists, details, status, review decisions and export",
        ["Reports"] = "HTML and PDF reports of finished scans",
        ["Rules"] = "WCAG success criteria and the rule engine's rules",
        ["AI"] = "Optional AI providers, explanations and fix suggestions",
        ["Appearance"] = "The panel's theme colour",
        ["Toolbar"] = "The visitor toolbar script and its settings per project",
        ["Health"] = "Health check",
    };

    /// <summary>A stable id from the method and path, for example <c>getApiProjectsIdScans</c>.</summary>
    private static string OperationId(string? method, string? path)
    {
        var words = (path ?? string.Empty)
            .Split(['/', '-', '{', '}'], StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Split(':')[0])
            .Where(word => word.Length > 0)
            .Select(word => char.ToUpperInvariant(word[0]) + word[1..]);
        return (method ?? "get").ToLowerInvariant() + string.Concat(words);
    }

    private static void AddProblem(OpenApiOperation operation, OpenApiOperationTransformerContext context, int status, string description)
    {
        operation.Responses ??= [];
        var key = status.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (operation.Responses.ContainsKey(key))
        {
            return;
        }

        operation.Responses[key] = new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, IOpenApiMediaType>
            {
                ["application/problem+json"] = new OpenApiMediaType { Schema = ProblemSchema(context) },
            },
        };
    }

    private static IOpenApiSchema ProblemSchema(OpenApiOperationTransformerContext context)
    {
        var document = context.Document!;
        document.Components ??= new OpenApiComponents();
        document.Components.Schemas ??= new Dictionary<string, IOpenApiSchema>();
        if (!document.Components.Schemas.ContainsKey(nameof(ProblemDetails)))
        {
            document.Components.Schemas[nameof(ProblemDetails)] = new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Description = "Problem details (RFC 9457).",
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["type"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                    ["title"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                    ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer | JsonSchemaType.Null, Format = "int32" },
                    ["detail"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                    ["instance"] = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null },
                },
            };
        }

        return new OpenApiSchemaReference(nameof(ProblemDetails), document);
    }

    /// <summary>Describes query parameters an endpoint reads from the query string itself.</summary>
    public static RouteHandlerBuilder WithQuery(this RouteHandlerBuilder builder, params (string Name, string Description)[] parameters) =>
        builder.AddOpenApiOperationTransformer((operation, _, _) =>
        {
            operation.Parameters ??= [];
            foreach (var (name, description) in parameters)
            {
                operation.Parameters.Add(new OpenApiParameter
                {
                    Name = name,
                    In = ParameterLocation.Query,
                    Description = description,
                    Schema = new OpenApiSchema { Type = JsonSchemaType.String },
                });
            }

            return Task.CompletedTask;
        });

    /// <summary>The filters, sorting and paging of the issue lists (see <see cref="IssueQuery"/>).</summary>
    public static readonly (string, string)[] IssueListQuery =
    [
        ("impact", "Severities, repeatable: critical, serious, moderate, minor"),
        ("criterion", "Success criterion numbers, repeatable, for example 1.4.3"),
        ("level", "WCAG level, cumulative: A, AA (A and AA) or AAA (all three); repeated, the highest counts"),
        ("url", "Part of a page address, case-insensitive"),
        ("viewport", "Screen sizes, repeatable"),
        ("kind", "Finding types, repeatable: violation, needsReview; without it, violation only"),
        ("status", "Issue statuses, repeatable: open, fixed, ignored, falsePositive"),
        ("review", "Review decisions, repeatable: pending, later, notProblem, problem"),
        ("shared", "true: issues found on two or more pages (shared elements); false: on one page only"),
        ("element", "Part of an element's selector or HTML, case-insensitive"),
        ("change", "Changes since the scan before, repeatable: new, reopened, recurring"),
        ("assignee", "me (the signed-in user), none (unassigned) or a user's id"),
        ("sort", "pages, impact, occurrences, rule, firstSeen or lastSeen"),
        ("dir", "asc or desc"),
        ("page", "Page number, from 1"),
        ("pageSize", "Items per page"),
        ("lang", "Language of the success criterion names: en, tr, de, fr, es, it, nl, pt or pl"),
    ];

    public static readonly (string, string)[] ExportQuery =
    [
        ("format", "csv or json (required)"),
        ("delimiter", "CSV only: comma or semicolon"),
    ];
}
