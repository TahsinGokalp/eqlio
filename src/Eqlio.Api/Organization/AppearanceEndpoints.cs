using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Organization;

/// <summary>The panel's theme colour, the same for everyone on the installation.</summary>
public static class AppearanceEndpoints
{
    public static void MapAppearanceEndpoints(this RouteGroupBuilder api)
    {
        // The sign-in and first-run pages are shown in the theme colour too; it is not a secret.
        api.MapGet("/appearance", Get)
            .WithTags("Appearance")
            .AllowAnonymous()
            .WithSummary("The panel's theme colour: a ready palette or the organisation's own colour")
            .Produces<AppearanceDto>();
        api.MapPut("/appearance", Update).RequireRole(UserRole.Admin)
            .WithTags("Appearance")
            .WithSummary("Set the panel's theme colour; a custom colour needs 4.5:1 against the light theme's backgrounds")
            .Produces<AppearanceDto>()
            .ProducesValidationProblem();
    }

    private static async Task<IResult> Get(EqlioDbContext db, CancellationToken cancellationToken)
    {
        var settings = await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(AppearanceDto.From(settings?.Appearance ?? new AppearanceSettings()));
    }

    private static async Task<IResult> Update(
        AppearanceRequest request, EqlioDbContext db, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(out var appearance, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.OrganizationSettings.FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            settings = new OrganizationSettings();
            db.OrganizationSettings.Add(settings);
        }

        settings.Appearance = appearance;
        settings.UpdatedAt = time.GetUtcNow();
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException) when (db.Entry(settings).State == EntityState.Added)
        {
            // Another request created the row first; the last save wins, as it would have anyway.
            db.Entry(settings).State = EntityState.Detached;
            var existing = await db.OrganizationSettings.FirstAsync(cancellationToken);
            existing.Appearance = appearance;
            existing.UpdatedAt = time.GetUtcNow();
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.Ok(AppearanceDto.From(appearance));
    }
}

/// <param name="Palette">One of indigo, blue, teal, green, violet, magenta, orange, graphite, or custom.</param>
/// <param name="CustomColor">The organisation's colour as #rrggbb; only with the custom palette.</param>
public record AppearanceDto(string Palette, string? CustomColor)
{
    public static AppearanceDto From(AppearanceSettings settings) => new(settings.Palette, settings.CustomColor);
}

/// <summary>The body of the appearance update.</summary>
/// <param name="Palette">One of indigo, blue, teal, green, violet, magenta, orange, graphite, or custom.</param>
/// <param name="CustomColor">Required with the custom palette: #rrggbb or #rgb, with at least 4.5:1 against the light theme's backgrounds.</param>
public record AppearanceRequest(string? Palette = null, string? CustomColor = null)
{
    public bool TryValidate(out AppearanceSettings appearance, out Dictionary<string, string[]> errors)
    {
        errors = [];
        var palette = Palette?.Trim().ToLowerInvariant() ?? string.Empty;
        string? color = null;

        if (palette == AppearanceRules.Custom)
        {
            color = AppearanceRules.NormalizeColor(CustomColor);
            if (color is null)
            {
                errors["customColor"] = ["Enter a colour as #rrggbb."];
            }
            else if (AppearanceRules.LowestContrast(color) < AppearanceRules.MinContrast)
            {
                errors["customColor"] =
                [
                    $"Choose a darker colour: it needs a contrast of at least {AppearanceRules.MinContrast}:1 with the light theme's backgrounds and with white text.",
                ];
            }
        }
        else if (!AppearanceRules.Palettes.Contains(palette))
        {
            errors["palette"] = [$"Choose one of: {string.Join(", ", AppearanceRules.Palettes)}, {AppearanceRules.Custom}."];
        }

        appearance = new AppearanceSettings { Palette = palette, CustomColor = color };
        return errors.Count == 0;
    }
}
