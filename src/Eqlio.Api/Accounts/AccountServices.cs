using System.Threading.RateLimiting;
using Eqlio.Core;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;

namespace Eqlio.Api.Accounts;

public static class AccountServices
{
    public const string AttemptsPolicy = "account-attempts";
    public const string SessionCookieName = "eqlio.session";
    public const string AntiforgeryCookieName = "eqlio.antiforgery";

    /// <summary>Readable cookie holding the request token; the interface copies it into <see cref="AntiforgeryHeaderName"/>.</summary>
    public const string RequestTokenCookieName = "XSRF-TOKEN";

    public const string AntiforgeryHeaderName = "X-XSRF-TOKEN";

    public static IServiceCollection AddEqlioAccounts(
        this IServiceCollection services, IConfiguration configuration, KeyRingCertificates? keyRingCertificates = null)
    {
        var options = configuration.GetSection(AccountOptions.Section).Get<AccountOptions>() ?? new AccountOptions();
        services.Configure<AccountOptions>(configuration.GetSection(AccountOptions.Section));

        var dataProtection = services.AddDataProtection()
            .SetApplicationName("Eqlio")
            .PersistKeysToDbContext<EqlioDbContext>();
        keyRingCertificates?.ApplyTo(dataProtection);

        services.AddAuthentication(ApiTokenDefaults.SelectorScheme)
            .AddPolicyScheme(ApiTokenDefaults.SelectorScheme, null, selector =>
                selector.ForwardDefaultSelector = context => ApiTokenDefaults.HasBearer(context.Request)
                    ? ApiTokenDefaults.Scheme
                    : IdentityConstants.ApplicationScheme)
            .AddScheme<AuthenticationSchemeOptions, ApiTokenHandler>(ApiTokenDefaults.Scheme, null)
            .AddIdentityCookies();

        services.AddIdentityCore<EqlioUser>(identity =>
            {
                identity.User.RequireUniqueEmail = true;

                // Length over composition rules, as current password guidance recommends.
                identity.Password.RequiredLength = 12;
                identity.Password.RequireDigit = false;
                identity.Password.RequireLowercase = false;
                identity.Password.RequireUppercase = false;
                identity.Password.RequireNonAlphanumeric = false;
                identity.Password.RequiredUniqueChars = 4;

                identity.Lockout.AllowedForNewUsers = true;
                // Per client address the sign-in endpoint locks after MaxFailedAttempts (see AttemptTracker);
                // the account itself only after many more, so it cannot easily be kept locked by someone else.
                identity.Lockout.MaxFailedAccessAttempts = options.AccountLockoutAttempts;
                identity.Lockout.DefaultLockoutTimeSpan = options.LockoutDuration;
            })
            .AddRoles<EqlioRole>()
            .AddEntityFrameworkStores<EqlioDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        services.Configure<SecurityStampValidatorOptions>(validator =>
            validator.ValidationInterval = TimeSpan.FromMinutes(1));

        services.ConfigureApplicationCookie(cookie =>
        {
            cookie.Cookie.Name = SessionCookieName;
            cookie.Cookie.HttpOnly = true;
            cookie.Cookie.SameSite = SameSiteMode.Strict;
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            cookie.ExpireTimeSpan = options.SessionLifetime;
            cookie.SlidingExpiration = true;

            // An API answers with status codes; it never redirects to a login page.
            cookie.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            cookie.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization();
        services.AddSingleton<AttemptTracker>();

        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.HeaderName = AntiforgeryHeaderName;
            antiforgery.Cookie.Name = AntiforgeryCookieName;
            antiforgery.Cookie.HttpOnly = true;
            antiforgery.Cookie.SameSite = SameSiteMode.Strict;
            antiforgery.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            // Requests signed with an API token share a budget per token; sessions are not limited here.
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.User.TokenId() is { } tokenId
                    ? RateLimitPartition.GetFixedWindowLimiter("token:" + tokenId, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.TokenRequestLimit,
                        Window = options.TokenRequestWindow,
                        QueueLimit = 0,
                    })
                    : RateLimitPartition.GetNoLimiter(string.Empty));
            limiter.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                return ValueTask.CompletedTask;
            };
            limiter.AddPolicy(AttemptsPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.AttemptLimit,
                        Window = options.AttemptWindow,
                        QueueLimit = 0,
                    }));
        });

        return services;
    }

    /// <summary>Sign-in through an OpenID Connect provider set up in the interface (see <see cref="SingleSignOnEndpoints"/>).</summary>
    public static IServiceCollection AddEqlioSingleSignOn(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<SingleSignOnOptions>(configuration.GetSection(SingleSignOnOptions.Section));
        services.AddHttpClient(OidcProvider.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(20))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
        services.AddSingleton<OidcProvider>();
        services.AddSingleton<SamlProvider>();
        services.AddSingleton<LdapDirectory>();
        return services;
    }

    /// <summary>
    /// Issues a fresh request token for <paramref name="context"/>'s current user and stores it in a cookie
    /// the interface can read. Call again whenever the signed-in user changes, because tokens are tied to the user.
    /// </summary>
    public static void IssueRequestToken(this HttpContext context)
    {
        var antiforgery = context.RequestServices.GetRequiredService<IAntiforgery>();
        var tokens = antiforgery.GetAndStoreTokens(context);
        context.Response.Cookies.Append(RequestTokenCookieName, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            SameSite = SameSiteMode.Strict,
            Secure = context.Request.IsHttps,
            Path = "/",
        });
    }
}
