using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>Why a user the provider signed in could not be signed in to Eqlio; the code goes to the sign-in page.</summary>
public enum SingleSignOnRefusal
{
    /// <summary>The provider sent no e-mail address, and the user is not linked yet.</summary>
    EmailMissing,

    /// <summary>The provider does not vouch for the e-mail address, so it may not link or create an account.</summary>
    EmailNotVerified,

    /// <summary>No account has this address and accounts are not created on first sign-in.</summary>
    NoAccount,

    /// <summary>The address's domain is not one of the allowed domains.</summary>
    DomainNotAllowed,

    Disabled,

    /// <summary>The account with this address is already linked to another user of the same provider.</summary>
    LinkedElsewhere,

    InvitationExpired,
}

/// <summary>Finds, links or creates the Eqlio account for a user the provider signed in.</summary>
public static class SingleSignOnAccounts
{
    /// <summary>The name of the provider in the user's external logins: one per issuer.</summary>
    public static string LoginProvider(string issuer) => "oidc:" + issuer;

    /// <summary>
    /// The account for <paramref name="identity"/>. An account already linked to the provider's user is taken as it
    /// is. Otherwise an account is linked by its e-mail address, or created, only when the provider vouches for the
    /// address: an address the provider has not verified could belong to anyone, and linking on it would hand them the
    /// account. Security events are added to <paramref name="db"/> but not saved.
    /// </summary>
    public static async Task<(EqlioUser? User, SingleSignOnRefusal? Refusal)> ResolveAsync(
        HttpContext context,
        EqlioDbContext db,
        UserManager<EqlioUser> users,
        SingleSignOnSettings settings,
        ProviderIdentity identity,
        DateTimeOffset now)
    {
        var loginProvider = LoginProvider(identity.Issuer);
        var user = await users.FindByLoginAsync(loginProvider, identity.Subject);
        if (user is not null)
        {
            if (user.DisabledAt is not null)
            {
                return (null, SingleSignOnRefusal.Disabled);
            }

            Act(context, user);
            await ApplyRoleAsync(context, db, users, settings, identity, user);
            return (user, null);
        }

        if (identity.Email is not { } email || !AccountEndpoints.IsEmail(email))
        {
            return (null, SingleSignOnRefusal.EmailMissing);
        }

        user = await users.FindByEmailAsync(email);
        if (user is not null)
        {
            if (!identity.EmailVerified)
            {
                return (null, SingleSignOnRefusal.EmailNotVerified);
            }

            if (user.DisabledAt is not null)
            {
                return (null, SingleSignOnRefusal.Disabled);
            }

            if ((await users.GetLoginsAsync(user)).Any(login => login.LoginProvider == loginProvider))
            {
                return (null, SingleSignOnRefusal.LinkedElsewhere);
            }

            Act(context, user);
            if (user.InvitationHash is not null)
            {
                // Signing in through the provider accepts an open invitation, as choosing a password would.
                if (user.InvitationExpiresAt <= now)
                {
                    return (null, SingleSignOnRefusal.InvitationExpired);
                }

                user.InvitationHash = null;
                user.InvitationExpiresAt = null;
                db.Record(context, SecurityEventKind.InvitationAccepted, "single sign-on", user);
            }

            user.EmailConfirmed = true;
            Check(await users.UpdateAsync(user));
            Check(await users.AddLoginAsync(user, new UserLoginInfo(loginProvider, identity.Subject, identity.Issuer)));
            db.Record(context, SecurityEventKind.SingleSignOnLinked, identity.Issuer, user);
            await ApplyRoleAsync(context, db, users, settings, identity, user);
            return (user, null);
        }

        if (settings.SignUp == SingleSignOnSignUp.Closed)
        {
            return (null, SingleSignOnRefusal.NoAccount);
        }

        if (!identity.EmailVerified)
        {
            return (null, SingleSignOnRefusal.EmailNotVerified);
        }

        if (settings.SignUp == SingleSignOnSignUp.AllowedDomains
            && !settings.AllowedDomains.Contains(email[(email.LastIndexOf('@') + 1)..].ToLowerInvariant()))
        {
            return (null, SingleSignOnRefusal.DomainNotAllowed);
        }

        user = new EqlioUser
        {
            Id = Guid.CreateVersion7(),
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            CreatedAt = now,
            Role = MappedRole(settings, identity) ?? UserRole.Viewer,
        };
        Check(await users.CreateAsync(user));
        Check(await users.AddLoginAsync(user, new UserLoginInfo(loginProvider, identity.Subject, identity.Issuer)));
        Act(context, user);
        db.Record(context, SecurityEventKind.SingleSignOnUserCreated, user.Role.Name(), user);
        return (user, null);
    }

    /// <summary>
    /// The highest role the user's groups map to, viewer when none matches; null when roles are not taken from the
    /// provider.
    /// </summary>
    public static UserRole? MappedRole(SingleSignOnSettings settings, ProviderIdentity identity)
    {
        if (settings.RoleClaim is null || settings.RoleMappings.Count == 0)
        {
            return null;
        }

        return settings.RoleMappings
            .Where(mapping => identity.RoleValues.Contains(mapping.Value, StringComparer.Ordinal))
            .Select(mapping => (UserRole?)mapping.Role)
            .Max() ?? UserRole.Viewer;
    }

    /// <summary>
    /// With role mapping set, the provider decides the role at every sign-in, so a user taken out of a group loses
    /// its role. Owners are left alone: that role is only given and taken in Eqlio.
    /// </summary>
    private static async Task ApplyRoleAsync(
        HttpContext context, EqlioDbContext db, UserManager<EqlioUser> users, SingleSignOnSettings settings, ProviderIdentity identity, EqlioUser user)
    {
        if (user.Role == UserRole.Owner || MappedRole(settings, identity) is not { } role || role == user.Role)
        {
            return;
        }

        var detail = $"{user.Role.Name()} → {role.Name()}";
        user.Role = role;
        Check(await users.UpdateAsync(user));
        db.Record(context, SecurityEventKind.SingleSignOnRoleChanged, detail, user);
    }

    /// <summary>Whether a password may be used to sign in now.</summary>
    public static async Task<bool> LocalSignInAllowedAsync(EqlioDbContext db, CancellationToken cancellationToken) =>
        !await db.SingleSignOnSettings.AnyAsync(s => s.LocalSignInDisabled, cancellationToken);

    public static IResult LocalSignInDisabled() => Results.Problem(
        title: "Signing in with a password is turned off; sign in with your organisation account.",
        statusCode: StatusCodes.Status409Conflict,
        extensions: new Dictionary<string, object?> { ["code"] = "localSignInDisabled" });

    // The security log names the user who signed in as the one who made the change.
    private static void Act(HttpContext context, EqlioUser user) =>
        context.Items[typeof(CurrentUser)] = new CurrentUser(user.Id, user.Email ?? string.Empty, user.Role);

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("The account could not be saved: " + string.Join(" ", result.Errors.Select(e => e.Code)));
        }
    }
}
