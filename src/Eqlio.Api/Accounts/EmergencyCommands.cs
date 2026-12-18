using System.Security.Cryptography;
using Eqlio.Core;
using Eqlio.Core.Accounts;
using Eqlio.Core.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Accounts;

/// <summary>
/// Commands run on the server, for an owner who cannot sign in: password sign-in turned off while the identity
/// provider is down or misconfigured, or an account made through single sign-on that has no password.
/// Whoever can run them can already read the database, so they ask for nothing more.
/// </summary>
public static class EmergencyCommands
{
    public const string EnableLocalSignIn = "enable-local-sign-in";
    public const string ResetPassword = "reset-password";

    public static bool IsCommand(string[] args) => args is [EnableLocalSignIn, ..] or [ResetPassword, ..];

    public static async Task<int> RunAsync(string[] args, IConfiguration configuration, string contentRoot)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddSingleton(TimeProvider.System);
        services.AddEqlioData(configuration.GetEqlioConnectionString());
        services.AddEqlioAccounts(configuration, KeyRingCertificates.FromConfiguration(configuration, contentRoot));
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<EqlioDbContext>();
        await db.Database.MigrateAsync();

        switch (args)
        {
            case [EnableLocalSignIn]:
                return await EnableLocalSignInAsync(db);
            case [ResetPassword, var email]:
                return await ResetPasswordAsync(db, scope.ServiceProvider.GetRequiredService<UserManager<EqlioUser>>(), email);
            default:
                await Console.Error.WriteLineAsync($"Usage: {EnableLocalSignIn} | {ResetPassword} <e-mail address>");
                return 2;
        }
    }

    private static async Task<int> EnableLocalSignInAsync(EqlioDbContext db)
    {
        var changed = await db.SingleSignOnSettings
            .Where(s => s.LocalSignInDisabled)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LocalSignInDisabled, false));
        changed += await db.SamlSettings
            .Where(s => s.LocalSignInDisabled)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LocalSignInDisabled, false));
        changed += await db.LdapSettings
            .Where(s => s.LocalSignInDisabled)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.LocalSignInDisabled, false));
        if (changed == 0)
        {
            Console.WriteLine("Signing in with a password is already allowed.");
            return 0;
        }

        Log(db, SecurityEventKind.LocalSignInEnabledFromCommandLine, null);
        await db.SaveChangesAsync();
        Console.WriteLine("Signing in with a password is allowed again. Owners without a password can get one with: " + ResetPassword + " <e-mail address>");
        return 0;
    }

    private static async Task<int> ResetPasswordAsync(EqlioDbContext db, UserManager<EqlioUser> users, string email)
    {
        var user = await users.FindByEmailAsync(email.Trim());
        if (user is null || user.InvitationHash is not null)
        {
            await Console.Error.WriteLineAsync("No active account has this e-mail address.");
            return 1;
        }

        if (user.DisabledAt is not null)
        {
            await Console.Error.WriteLineAsync("This account is disabled; an owner can enable it under Users.");
            return 1;
        }

        // Shown once on the terminal, so it never has to be typed into a command line or its history.
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)).Replace('+', '-').Replace('/', '_');
        if (user.PasswordHash is not null)
        {
            Check(await users.RemovePasswordAsync(user));
        }

        Check(await users.AddPasswordAsync(user, password));
        Check(await users.SetLockoutEndDateAsync(user, null));
        Check(await users.ResetAccessFailedCountAsync(user));
        // Ends the user's other sessions.
        Check(await users.UpdateSecurityStampAsync(user));

        Log(db, SecurityEventKind.PasswordResetFromCommandLine, user);
        await db.SaveChangesAsync();
        Console.WriteLine($"New password for {user.Email}: {password}");
        Console.WriteLine("Sign in with it and change it in the account menu.");
        if (!await SingleSignOnAccounts.LocalSignInAllowedAsync(db, CancellationToken.None))
        {
            Console.WriteLine($"Signing in with a password is turned off; run {EnableLocalSignIn} first.");
        }

        return 0;
    }

    private static void Log(EqlioDbContext db, SecurityEventKind kind, EqlioUser? target) =>
        db.SecurityEvents.Add(new SecurityEvent
        {
            At = TimeProvider.System.GetUtcNow(),
            Kind = kind,
            TargetUserId = target?.Id,
            TargetEmail = target?.Email,
            Detail = "command line",
        });

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
