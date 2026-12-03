using System.Net;
using Eqlio.Api;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;
using Microsoft.OpenApi.Reader;

namespace Eqlio.Tests.Accounts;

[Collection(PostgresCollection.Name)]
public sealed class OpenApiTests(PostgresFixture postgres)
{
    [Fact]
    public async Task The_description_is_valid_and_lists_every_public_endpoint()
    {
        await using var app = new EqlioApp(postgres.NewDatabase());
        var response = await app.CreateClient().GetAsync(ApiDocumentation.DocumentPath);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();

        var settings = new OpenApiReaderSettings();
        var result = OpenApiDocument.Parse(json, OpenApiConstants.Json, settings);
        Assert.Empty(result.Diagnostic?.Errors ?? []);
        var document = result.Document!;
        Assert.Empty(document.Validate(ValidationRuleSet.GetDefaultRuleSet()) ?? []);

        // Every mapped endpoint but the fallbacks and the description itself is described, with each method.
        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<HttpMethodMetadata>() is not null)
            .Where(endpoint => !endpoint.RoutePattern.RawText!.StartsWith("/openapi", StringComparison.Ordinal))
            .Where(endpoint => endpoint.Metadata.GetMetadata<IExcludeFromDescriptionMetadata>() is not { ExcludeFromDescription: true })
            .ToList();
        Assert.True(endpoints.Count > 40);

        foreach (var endpoint in endpoints)
        {
            var path = "/" + System.Text.RegularExpressions.Regex.Replace(endpoint.RoutePattern.RawText!.Trim('/'), @"\{(\w+)(:[^}]*)?\}", "{$1}");
            path = path.Length > 1 ? path.TrimEnd('/') : path;
            Assert.True(document.Paths.ContainsKey(path), $"{path} is missing");
            var operations = document.Paths[path].Operations!;
            foreach (var method in endpoint.Metadata.GetMetadata<HttpMethodMetadata>()!.HttpMethods)
            {
                Assert.True(operations.ContainsKey(new HttpMethod(method)), $"{method} {path} is missing");
                var operation = operations[new HttpMethod(method)];
                Assert.False(string.IsNullOrEmpty(operation.Summary), $"{method} {path} has no summary");
                Assert.NotEmpty(operation.Tags ?? new HashSet<OpenApiTagReference>());
            }
        }

        // Endpoints that need a user name both ways in, and describe the error answers as problem details.
        var projects = document.Paths["/api/projects"].Operations![HttpMethod.Post];
        Assert.Equal(2, projects.Security!.Count);
        Assert.Contains("201", projects.Responses!.Keys);
        Assert.Contains("application/problem+json", projects.Responses["401"].Content!.Keys);
        Assert.Contains("application/problem+json", projects.Responses["429"].Content!.Keys);

        // A read-only token is refused on changes, and a token may expire or be read-only.
        Assert.Contains("403", projects.Responses.Keys);
        Assert.DoesNotContain("403", document.Paths["/api/projects"].Operations![HttpMethod.Get].Responses!.Keys);
        Assert.Contains("expired", document.Paths["/api/projects"].Operations![HttpMethod.Get].Responses!["401"].Description, StringComparison.Ordinal);
        var createToken = (OpenApiSchema)document.Components!.Schemas!["CreateApiTokenRequest"];
        Assert.Contains("expiresInDays", createToken.Properties!.Keys);
        Assert.Contains("scope", createToken.Properties.Keys);
        Assert.Contains("expiresAt", ((OpenApiSchema)document.Components.Schemas["ApiTokenDto"]).Properties!.Keys);
        Assert.Contains("ProblemDetails", document.Components!.Schemas!.Keys);
        Assert.Contains("HttpValidationProblemDetails", document.Components.Schemas.Keys);
        Assert.Contains("ProjectDetail", document.Components.Schemas.Keys);
        Assert.Contains("bearer", document.Components.SecuritySchemes!.Keys);

        var login = document.Paths["/api/auth/login"].Operations![HttpMethod.Post];
        Assert.All(login.Security!, requirement => Assert.Empty(requirement));

        var operationIds = document.Paths.Values.SelectMany(item => item.Operations!.Values).Select(operation => operation.OperationId).ToList();
        Assert.DoesNotContain(null, operationIds);
        Assert.Equal(operationIds.Count, operationIds.Distinct().Count());

        // Every operation names an error answer, and the server is the installation itself.
        foreach (var (path, item) in document.Paths)
        {
            foreach (var (method, operation) in item.Operations!)
            {
                Assert.True(operation.Responses!.Keys.Any(key => key.StartsWith('4')), $"{method} {path} has no 4xx answer");
            }
        }

        Assert.Equal("/", Assert.Single(document.Servers!).Url);

        var issues = document.Paths["/api/projects/{id}/issues"].Operations![HttpMethod.Get];
        Assert.Contains(issues.Parameters!, parameter => parameter.Name == "status");

        // Changing every issue the filters match takes the list's filters, but not its paging.
        var filtered = document.Paths["/api/projects/{id}/issues/status"].Operations![HttpMethod.Post];
        Assert.Contains(filtered.Parameters!, parameter => parameter.Name == "impact");
        Assert.DoesNotContain(filtered.Parameters!, parameter => parameter.Name == "page");
        Assert.Contains("409", filtered.Responses!.Keys);
        Assert.Contains("IssueFilteredChangeRequest", document.Components.Schemas.Keys);
    }
}
