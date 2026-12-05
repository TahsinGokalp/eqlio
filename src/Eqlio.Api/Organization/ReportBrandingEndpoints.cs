using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Organization;

/// <summary>
/// The organisation's name and logo at the top of reports, with the theme colour, and a project's own logo that
/// replaces the installation's in that project's reports.
/// </summary>
public static class ReportBrandingEndpoints
{
    public static void MapReportBrandingEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/report-branding").WithTags("Appearance");
        group.MapGet("/", Get)
            .WithSummary("The organisation's name, logo and colour shown at the top of reports")
            .Produces<ReportBrandingDto>();
        group.MapPut("/", UpdateName).RequireRole(UserRole.Admin)
            .WithSummary("Set the organisation's name shown at the top of reports; empty removes it")
            .Produces<ReportBrandingDto>()
            .ProducesValidationProblem();
        group.MapPut("/logo", (ReportLogoRequest request, EqlioDbContext db, TimeProvider time, CancellationToken ct) =>
                PutLogo(null, request, db, time, ct))
            .RequireRole(UserRole.Admin)
            .WithSummary("Upload or replace the reports' logo (PNG or SVG as a data: address, at most 256 KiB; an SVG is cleaned of scripts and outside references) or change its text alternative")
            .Produces<ReportLogoDto>()
            .ProducesValidationProblem();
        group.MapDelete("/logo", (EqlioDbContext db, CancellationToken ct) => DeleteLogo(null, db, ct))
            .RequireRole(UserRole.Admin)
            .WithSummary("Remove the reports' logo")
            .Produces(StatusCodes.Status204NoContent);

        var project = api.MapGroup("/projects/{id:guid}/report-logo").WithTags("Projects");
        project.MapGet("/", GetProjectLogo)
            .WithSummary("The project's own report logo, used instead of the installation's; 404 when it has none")
            .Produces<ReportLogoDto>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        project.MapPut("/", async (Guid id, ReportLogoRequest request, EqlioDbContext db, TimeProvider time, CancellationToken ct) =>
                await db.Projects.AnyAsync(p => p.Id == id, ct) ? await PutLogo(id, request, db, time, ct) : Results.NotFound())
            .RequireRole(UserRole.Admin)
            .WithSummary("Upload or replace the project's own report logo, or change its text alternative")
            .Produces<ReportLogoDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        project.MapDelete("/", (Guid id, EqlioDbContext db, CancellationToken ct) => DeleteLogo(id, db, ct))
            .RequireRole(UserRole.Admin)
            .WithSummary("Remove the project's own report logo; its reports show the installation's again")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<IResult> Get(EqlioDbContext db, CancellationToken cancellationToken) =>
        Results.Ok(await LoadAsync(db, cancellationToken));

    private static async Task<ReportBrandingDto> LoadAsync(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var settings = await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var logo = await db.ReportLogos.AsNoTracking().FirstOrDefaultAsync(l => l.ProjectId == null, cancellationToken);
        return new ReportBrandingDto(
            settings?.ReportOrganisationName,
            logo is null ? null : ReportLogoDto.From(logo),
            AppearanceRules.ReportColor(settings?.Appearance));
    }

    private static async Task<IResult> UpdateName(
        ReportBrandingRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var name = request.OrganisationName?.Trim();
        if (name?.Length > ReportLogoRules.MaxOrganisationNameLength)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["organisationName"] = [$"Enter at most {ReportLogoRules.MaxOrganisationNameLength} characters."],
            });
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        settings.ReportOrganisationName = string.IsNullOrEmpty(name) ? null : name;
        settings.UpdatedAt = time.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (db.Entry(settings).State == EntityState.Added)
        {
            // Another request created the row first; the last save wins.
            db.Entry(settings).State = EntityState.Detached;
            var existing = await db.OrganizationSettings.FirstAsync(cancellationToken);
            existing.ReportOrganisationName = settings.ReportOrganisationName;
            existing.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(await LoadAsync(db, cancellationToken));
    }

    private static async Task<IResult> GetProjectLogo(Guid id, EqlioDbContext db, CancellationToken cancellationToken)
    {
        var logo = await db.ReportLogos.AsNoTracking().FirstOrDefaultAsync(l => l.ProjectId == id, cancellationToken);
        return logo is null ? Results.NotFound() : Results.Ok(ReportLogoDto.From(logo));
    }

    private static async Task<IResult> PutLogo(
        Guid? projectId, ReportLogoRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        var logo = await db.ReportLogos.FirstOrDefaultAsync(l => l.ProjectId == projectId, cancellationToken);
        var errors = new Dictionary<string, string[]>();
        string? contentType = null;
        byte[]? data = null;
        if (request.File is not null)
        {
            if (ReportLogoRules.TryRead(request.File, out var type, out var bytes) is { } error)
            {
                errors["file"] = [error];
            }
            else
            {
                (contentType, data) = (type, bytes);
            }
        }
        else if (logo is null)
        {
            errors["file"] = ["Upload the logo as a PNG or SVG file."];
        }

        var alt = request.AltText?.Trim() ?? string.Empty;
        if (alt.Length == 0)
        {
            errors["altText"] = ["Enter a text alternative for the logo, such as the organisation's name."];
        }
        else if (alt.Length > ReportLogoRules.MaxAltTextLength)
        {
            errors["altText"] = [$"Enter at most {ReportLogoRules.MaxAltTextLength} characters."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        if (logo is null)
        {
            logo = new ReportLogo { Id = Guid.CreateVersion7(), ProjectId = projectId };
            db.ReportLogos.Add(logo);
        }

        if (data is not null)
        {
            logo.ContentType = contentType!;
            logo.Data = data;
        }

        logo.AltText = alt;
        logo.UpdatedAt = time.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (db.Entry(logo).State == EntityState.Added && data is not null)
        {
            // Another request added the logo first; this one replaces it, as it would have a moment later.
            db.Entry(logo).State = EntityState.Detached;
            var existing = await db.ReportLogos.FirstAsync(l => l.ProjectId == projectId, cancellationToken);
            existing.ContentType = contentType!;
            existing.Data = data;
            existing.AltText = alt;
            existing.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
            logo = existing;
        }

        return Results.Ok(ReportLogoDto.From(logo));
    }

    private static async Task<IResult> DeleteLogo(Guid? projectId, EqlioDbContext db, CancellationToken cancellationToken)
    {
        await db.ReportLogos.Where(l => l.ProjectId == projectId).ExecuteDeleteAsync(cancellationToken);
        return Results.NoContent();
    }
}

/// <param name="OrganisationName">Shown at the top of reports; null when not set.</param>
/// <param name="Logo">The installation's report logo; null when not set.</param>
/// <param name="Color">The colour reports use: the theme colour, or the default one when it has less than 4.5:1 against white.</param>
public record ReportBrandingDto(string? OrganisationName, ReportLogoDto? Logo, string Color);

/// <param name="File">The logo as a data: address (image/png or image/svg+xml, base64), as stored after cleaning.</param>
/// <param name="AltText">The logo's text alternative.</param>
public record ReportLogoDto(string File, string ContentType, string AltText, DateTimeOffset UpdatedAt)
{
    public static ReportLogoDto From(ReportLogo logo) => new(logo.DataUri(), logo.ContentType, logo.AltText, logo.UpdatedAt);
}

/// <param name="OrganisationName">At most 200 characters; empty or null removes it.</param>
public record ReportBrandingRequest(string? OrganisationName = null);

/// <param name="File">A PNG or SVG file as a data: address (base64), at most 256 KiB; null keeps the stored file.</param>
/// <param name="AltText">Required: the logo's text alternative, at most 200 characters.</param>
public record ReportLogoRequest(string? File = null, string? AltText = null);
