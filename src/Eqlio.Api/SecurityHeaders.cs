namespace Eqlio.Api;

/// <summary>
/// Headers that keep the web interface from being framed or sniffed, and a content security policy that lets it load
/// only from this installation. Answers that set their own policy (reports, for example) keep it.
/// </summary>
public static class SecurityHeaders
{
    /// <summary>
    /// Styles may be inline: the interface writes the theme colours into a <c>style</c> element and components set
    /// positions in <c>style</c> attributes. Scripts may not.
    /// </summary>
    public const string ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: blob:; " +
        "font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.TryAdd("X-Content-Type-Options", "nosniff");
                headers.TryAdd("Referrer-Policy", "same-origin");

                // The toolbar script is loaded by other sites; framing and policies do not apply to it. The sign-language
                // player is framed by other sites and sets its own policy.
                if (!context.Request.Path.StartsWithSegments("/toolbar")
                    && !context.Request.Path.StartsWithSegments(SignLanguage.SignLanguagePublicEndpoints.Prefix))
                {
                    // Replaces the SAMEORIGIN the request-token code sets: the interface is never framed.
                    headers.XFrameOptions = "DENY";
                    headers.TryAdd("Content-Security-Policy", ContentSecurityPolicy);
                }

                return Task.CompletedTask;
            });
            return next(context);
        });
}
