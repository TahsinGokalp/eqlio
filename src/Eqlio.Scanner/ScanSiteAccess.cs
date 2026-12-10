using Eqlio.Core.Data;
using Eqlio.Core.Flows;
using Eqlio.Core.Projects;
using Eqlio.Core.Scans;
using Eqlio.Scanner.Flows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace Eqlio.Scanner;

/// <summary>
/// The sign-in details of a scan's project, and the session its sign-in flow leaves, so pages behind a sign-in are
/// opened again as the scan saw them (for alternative-text suggestions and AI reviews).
/// </summary>
public static class ScanSiteAccess
{
    /// <summary>The site access to open pages with, or the reason there is none: <c>pageFailed</c> or <c>signInFailed</c>.</summary>
    public sealed record Access(SiteAccess? Site, string? Problem);

    /// <summary>
    /// The sign-in details of the scan's project, and the session its sign-in flow leaves, so images behind a sign-in
    /// are taken as the scan saw them.
    /// </summary>
    public static async Task<Access> ForScanAsync(
        EqlioDbContext db,
        PageScanner scanner,
        Guid scanId,
        ILogger logger,
        SiteCredentialProtector? secrets,
        CancellationToken cancellationToken)
    {
        var project = await db.Scans.AsNoTracking()
            .Where(s => s.Id == scanId)
            .Join(db.Projects, s => s.ProjectId, p => p.Id, (s, p) => new { p.Id, p.BaseUrl, p.Authentication })
            .FirstOrDefaultAsync(cancellationToken);
        if (project is null)
        {
            return new Access(null, "pageFailed");
        }

        SiteAccess? access = null;
        if (project.Authentication is { } authentication)
        {
            if (secrets?.TryUnprotect(authentication.Cipher) is not { IsEmpty: false } credentials)
            {
                return new Access(null, "signInFailed");
            }

            access = new SiteAccess(authentication.Origin, credentials, authentication.SignInPattern);
        }

        var signIn = await db.UserFlows.AsNoTracking()
            .FirstOrDefaultAsync(flow => flow.ProjectId == project.Id && flow.Kind == UserFlowKind.SignIn, cancellationToken);
        if (signIn is null)
        {
            return new Access(access, null);
        }

        FlowSecrets? flowSecrets = null;
        if (signIn.SecretsCipher is { } cipher && (flowSecrets = secrets?.TryUnprotectFlow(cipher)) is null)
        {
            return new Access(null, "signInFailed");
        }

        access ??= new SiteAccess(ScanUrl.Origin(project.BaseUrl), new SiteCredentials(), null);
        await using var slot = await scanner.OpenSlotAsync(access);
        var page = await slot.OpenLivePageAsync(ScanViewport.Desktop);
        try
        {
            var runner = new FlowRunner(slot, page, project.BaseUrl, logger);
            runner.AddSecrets(flowSecrets);
            foreach (var step in signIn.Steps)
            {
                if (step.Action == FlowAction.Scan)
                {
                    continue;
                }

                if (await runner.RunAsync(step, signIn, flowSecrets, cancellationToken) is not null)
                {
                    return new Access(null, "signInFailed");
                }
            }

            access.StorageState = await page.Context.StorageStateAsync();
            return new Access(access, null);
        }
        catch (Exception exception) when (exception is PlaywrightException or TimeoutException)
        {
            logger.LogInformation(exception, "The sign-in flow of scan {ScanId} failed", scanId);
            return new Access(null, "signInFailed");
        }
        finally
        {
            await page.CloseAsync();
        }
    }
}
