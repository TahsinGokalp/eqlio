using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Projects;

/// <summary>
/// The sign-in details a project's scans send to its site. They are stored encrypted and never sent back: the API
/// only says which kinds are set and the names of the headers and cookies.
/// </summary>
public static class AuthenticationEndpoints
{
    public static void MapAuthenticationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/projects/{id:guid}/authentication").WithTags("Projects").RequireRole(UserRole.Admin);

        group.MapGet("/", Get)
            .WithSummary("Which sign-in details the project's scans send to its site; never their values")
            .Produces<AuthenticationDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut("/", Update)
            .WithSummary("Replace the sign-in details: basic authentication, headers and cookies, sent only to the project's site. A value left out keeps the stored one")
            .Produces<AuthenticationDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/", Delete)
            .WithSummary("Remove the sign-in details; the site is scanned signed out")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> Get(Guid id, EqlioDbContext db, SiteCredentialProtector secrets, CancellationToken cancellationToken)
    {
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        return project is null ? Results.NotFound() : Results.Ok(AuthenticationDto.From(project, secrets));
    }

    private static async Task<IResult> Update(
        Guid id, AuthenticationRequest request, HttpContext context, EqlioDbContext db, SiteCredentialProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        // Stored values are only kept for the site they were entered for; after the home address moved to another
        // site, each one has to be entered again.
        var origin = ScanUrl.Origin(project.BaseUrl);
        var stored = project.Authentication is { } current && current.Origin == origin ? secrets.TryUnprotect(current.Cipher) : null;

        if (!request.TryValidate(stored, out var credentials, out var signInPattern, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        project.Authentication = new SiteAuthentication
        {
            Cipher = secrets.Protect(credentials),
            Origin = origin,
            HasBasic = credentials.HasBasic,
            HeaderNames = [.. credentials.Headers.Select(header => header.Name)],
            CookieNames = [.. credentials.Cookies.Select(cookie => cookie.Name)],
            SignInPattern = signInPattern,
            UpdatedAt = time.GetUtcNow(),
        };
        project.UpdatedAt = time.GetUtcNow();
        db.Record(context, SecurityEventKind.SiteAuthenticationChanged, project.Name, projectId: project.Id);
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(AuthenticationDto.From(project, secrets));
    }

    private static async Task<IResult> Delete(Guid id, HttpContext context, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var project = await db.Projects.FirstOrDefaultAsync(project => project.Id == id, cancellationToken);
        if (project is null)
        {
            return Results.NotFound();
        }

        if (project.Authentication is not null)
        {
            db.Record(context, SecurityEventKind.SiteAuthenticationDeleted, project.Name, projectId: project.Id);
        }

        project.Authentication = null;
        project.UpdatedAt = time.GetUtcNow();
        await db.SaveChangesAsync(cancellationToken);
        return Results.NoContent();
    }
}

/// <summary>What the interface may know about a project's sign-in details.</summary>
/// <param name="Configured">Whether the project has sign-in details.</param>
/// <param name="Origin">The site they are sent to; only to it, never to other sites a page loads from.</param>
/// <param name="OriginMatches">
/// False when the home address has since moved to another site: the details are then not sent to it, and each value
/// has to be entered again.
/// </param>
/// <param name="HasBasic">Whether basic authentication is set.</param>
/// <param name="HeaderNames">The headers sent, by name.</param>
/// <param name="CookieNames">The cookies sent, by name.</param>
/// <param name="SignInPattern">The path pattern of the site's sign-in page.</param>
/// <param name="Unreadable">The stored details cannot be read any more (the key ring was lost); enter them again.</param>
/// <param name="SuggestedExcludePatterns">
/// Exclude patterns for sign-out links that the project's settings do not have yet: a scan that visits one ends its
/// own session.
/// </param>
public record AuthenticationDto(
    bool Configured,
    string? Origin,
    bool OriginMatches,
    bool HasBasic,
    IReadOnlyList<string> HeaderNames,
    IReadOnlyList<string> CookieNames,
    string? SignInPattern,
    bool Unreadable,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<string> SuggestedExcludePatterns)
{
    public static AuthenticationDto From(Project project, SiteCredentialProtector secrets)
    {
        if (project.Authentication is not { } authentication)
        {
            return new AuthenticationDto(false, null, true, false, [], [], null, false, null, []);
        }

        return new AuthenticationDto(
            true,
            authentication.Origin,
            authentication.Origin == ScanUrl.Origin(project.BaseUrl),
            authentication.HasBasic,
            authentication.HeaderNames,
            authentication.CookieNames,
            authentication.SignInPattern,
            secrets.TryUnprotect(authentication.Cipher) is null,
            authentication.UpdatedAt,
            SiteAuthenticationRules.MissingSuggestions(project.Settings.ExcludePatterns));
    }
}

/// <summary>The body of the sign-in details' update.</summary>
/// <param name="Basic">Basic authentication; left out or null for none. Both fields left out keep the stored pair.</param>
/// <param name="Headers">Request headers such as <c>Authorization</c>; a value left out keeps the stored value of that name.</param>
/// <param name="Cookies">Cookies of the site; a value left out keeps the stored value of that name.</param>
/// <param name="SignInPattern">
/// The path pattern of the site's sign-in page, for example <c>/login*</c>: a page that ends there means the session
/// ended. Optional; a page sent to another address that asks for a password is taken for the sign-in page too.
/// </param>
public record AuthenticationRequest(
    BasicAuthenticationRequest? Basic = null,
    List<NamedValueRequest?>? Headers = null,
    List<NamedValueRequest?>? Cookies = null,
    string? SignInPattern = null)
{
    private const string EnterAgain = "Enter the value again: stored values are only kept for the site they were entered for.";

    /// <param name="stored">The stored details, when they belong to the project's current site and can be read.</param>
    public bool TryValidate(
        SiteCredentials? stored, out SiteCredentials credentials, out string? signInPattern, out Dictionary<string, string[]> errors)
    {
        errors = [];
        credentials = new SiteCredentials();

        if (Basic is { } basic)
        {
            if (basic.UserName is null && basic.Password is null)
            {
                if (stored is { HasBasic: true })
                {
                    credentials.BasicUserName = stored.BasicUserName;
                    credentials.BasicPassword = stored.BasicPassword;
                }
                else
                {
                    errors["basic.userName"] = [EnterAgain];
                }
            }
            else
            {
                var userName = basic.UserName ?? string.Empty;
                if (userName.Length == 0 || userName.Length > SiteAuthenticationRules.UserNameMaxLength ||
                    userName.Contains(':') || userName.Any(char.IsControl))
                {
                    errors["basic.userName"] =
                        [$"Enter a user name of up to {SiteAuthenticationRules.UserNameMaxLength} characters, without a colon."];
                }

                if (basic.Password is not { } password)
                {
                    errors["basic.password"] = ["Enter the password that belongs to the user name."];
                }
                else if (password.Length > SiteAuthenticationRules.PasswordMaxLength || password.Any(char.IsControl))
                {
                    errors["basic.password"] = [$"Enter a password of up to {SiteAuthenticationRules.PasswordMaxLength} characters."];
                }

                credentials.BasicUserName = userName;
                credentials.BasicPassword = basic.Password;
            }
        }

        credentials.Headers = Values(
            Headers, "headers", SiteAuthenticationRules.MaxHeaders, stored?.Headers, StringComparer.OrdinalIgnoreCase, errors,
            name => SiteAuthenticationRules.IsToken(name) && !SiteAuthenticationRules.IsForbiddenHeader(name),
            "Enter a header name such as Authorization or X-Api-Key. Host, Cookie, User-Agent, Origin and other headers the browser sets itself cannot be used; enter cookies under cookies.",
            SiteAuthenticationRules.IsHeaderValue,
            $"Enter a value of up to {SiteAuthenticationRules.ValueMaxLength} characters on one line.");
        credentials.Cookies = Values(
            Cookies, "cookies", SiteAuthenticationRules.MaxCookies, stored?.Cookies, StringComparer.Ordinal, errors,
            SiteAuthenticationRules.IsToken,
            "Enter the cookie's name, without spaces, = or ;.",
            SiteAuthenticationRules.IsCookieValue,
            $"Enter the cookie's value of up to {SiteAuthenticationRules.ValueMaxLength} characters, without spaces, quotes, commas, semicolons or backslashes.");

        signInPattern = string.IsNullOrWhiteSpace(SignInPattern) ? null : SignInPattern.Trim();
        if (signInPattern is not null && !ScanSettingsRequest.IsPattern(signInPattern))
        {
            errors["signInPattern"] = ["Enter a path that starts with / and has no spaces, for example /login*."];
        }

        if (errors.Count == 0 && credentials.IsEmpty)
        {
            errors["basic"] = ["Enter basic authentication, a header or a cookie. To scan the site signed out, remove the sign-in details."];
        }

        return errors.Count == 0;
    }

    private static List<NamedValue> Values(
        List<NamedValueRequest?>? input,
        string field,
        int limit,
        List<NamedValue>? stored,
        StringComparer names,
        Dictionary<string, string[]> errors,
        Func<string, bool> isName,
        string nameError,
        Func<string, bool> isValue,
        string valueError)
    {
        var entries = (input ?? []).Where(entry => entry is not null).Select(entry => entry!).ToList();
        if (entries.Count > limit)
        {
            errors[field] = [$"Use at most {limit}."];
            return [];
        }

        var result = new List<NamedValue>();
        var seen = new HashSet<string>(names);
        for (var index = 0; index < entries.Count; index++)
        {
            var name = entries[index].Name?.Trim() ?? string.Empty;
            if (!isName(name))
            {
                errors[$"{field}[{index}].name"] = [nameError];
                continue;
            }

            if (!seen.Add(name))
            {
                errors[$"{field}[{index}].name"] = ["This name is listed twice."];
                continue;
            }

            var value = entries[index].Value;
            if (value is null)
            {
                if (stored?.FirstOrDefault(entry => names.Equals(entry.Name, name)) is { } kept)
                {
                    result.Add(kept with { Name = name });
                }
                else
                {
                    errors[$"{field}[{index}].value"] = [EnterAgain];
                }

                continue;
            }

            if (!isValue(value))
            {
                errors[$"{field}[{index}].value"] = [valueError];
                continue;
            }

            result.Add(new NamedValue(name, value));
        }

        return result;
    }
}

/// <summary>Basic authentication; both fields left out keep the stored user name and password.</summary>
public record BasicAuthenticationRequest(string? UserName = null, string? Password = null);

/// <summary>A header or a cookie; a value left out keeps the stored value of that name.</summary>
public record NamedValueRequest(string? Name = null, string? Value = null);
