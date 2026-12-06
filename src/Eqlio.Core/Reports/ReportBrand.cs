using Eqlio.Core.Data;
using Eqlio.Core.Organization;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Core.Reports;

/// <summary>
/// The organisation's name, logo and colour at the top of a report. The colour is the panel's theme colour, kept only
/// when it has 4.5:1 against white (<see cref="AppearanceRules.ReportColor"/>).
/// </summary>
/// <param name="LogoDataUri">The logo as a <c>data:</c> address, or null.</param>
/// <param name="LogoAltText">The logo's text alternative; set whenever there is a logo.</param>
public sealed record ReportBrand(string? OrganisationName, string? LogoDataUri, string? LogoAltText, string Color)
{
    /// <summary>No name and no logo, in the default colour: what reports looked like before branding.</summary>
    public static readonly ReportBrand None = new(null, null, null, AppearanceRules.PaletteColors[AppearanceRules.DefaultPalette]);

    public bool HasHeader => !string.IsNullOrWhiteSpace(OrganisationName) || LogoDataUri is not null;

    /// <summary>The installation's name and colour, and the project's own logo or else the installation's.</summary>
    public static async Task<ReportBrand> LoadAsync(EqlioDbContext db, Guid? projectId, CancellationToken cancellationToken)
    {
        var settings = await db.OrganizationSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        var logos = await db.ReportLogos
            .AsNoTracking()
            .Where(l => l.ProjectId == null || (projectId != null && l.ProjectId == projectId))
            .ToListAsync(cancellationToken);
        var logo = logos.FirstOrDefault(l => l.ProjectId is not null) ?? logos.FirstOrDefault(l => l.ProjectId is null);
        var name = settings?.ReportOrganisationName?.Trim();
        return new ReportBrand(
            string.IsNullOrEmpty(name) ? null : name,
            logo?.DataUri(),
            logo?.AltText,
            AppearanceRules.ReportColor(settings?.Appearance));
    }

    /// <summary>
    /// The report's banner, before its main content: the logo as an image with its text alternative and the
    /// organisation's name. Nothing when neither is set.
    /// </summary>
    internal void WriteHeader(ReportHtml.Writer writer)
    {
        if (!HasHeader)
        {
            return;
        }

        writer.Raw("<header class=\"brand\">\n");
        if (LogoDataUri is not null)
        {
            writer.Raw("<img class=\"brand-logo\" src=\"").Text(LogoDataUri).Raw("\" alt=\"").Text(LogoAltText).Raw("\">\n");
        }

        if (!string.IsNullOrWhiteSpace(OrganisationName))
        {
            writer.Raw("<p class=\"brand-name\">").Text(OrganisationName).Raw("</p>\n");
        }

        writer.Raw("</header>\n");
    }

    /// <summary>The content security policy of a report: no script and nothing loaded, except the logo written into it.</summary>
    internal const string ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; img-src data:";

    /// <summary>
    /// Styles of the banner and of the colour: headings and the rules above them take the colour, which has 4.5:1
    /// against white, so it can be text. The logo is no taller than 4rem and keeps its proportions.
    /// </summary>
    internal string Style() => $$"""
        :root { --brand: {{Color}}; }
        h1 { color: var(--brand); }
        h2 { border-top-color: var(--brand); }
        .brand { display: flex; flex-wrap: wrap; align-items: center; gap: .5rem 1rem; max-width: 60rem; margin: 0 auto 1.5rem; padding-bottom: .75rem; border-bottom: 3px solid var(--brand); }
        .brand-logo { display: block; max-height: 4rem; max-width: 16rem; width: auto; height: auto; }
        .brand-name { margin: 0; font-size: 1.15rem; font-weight: bold; overflow-wrap: anywhere; }
        @media print { .brand { max-width: none; } }
        """;
}
