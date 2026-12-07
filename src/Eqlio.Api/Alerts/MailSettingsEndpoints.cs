using Eqlio.Api.Accounts;
using Eqlio.Core.Accounts;
using Eqlio.Core.Ai;
using Eqlio.Core.Alerts;
using Eqlio.Core.Data;
using Microsoft.EntityFrameworkCore;

namespace Eqlio.Api.Alerts;

/// <summary>The mail server alerts are sent through, for the whole installation.</summary>
public static class MailSettingsEndpoints
{
    public static void MapMailSettingsEndpoints(this RouteGroupBuilder api)
    {
        var mail = api.MapGroup("/settings/mail").WithTags("Alerts").RequireRole(UserRole.Admin);
        mail.MapGet("/", Get)
            .WithSummary("The mail server alerts are sent through; the password is never sent back")
            .Produces<MailSettingsDto>();
        mail.MapPut("/", Update)
            .WithSummary("Set the mail server. A password left out keeps the stored one, an empty one removes it")
            .Produces<MailSettingsDto>()
            .ProducesValidationProblem();
        mail.MapDelete("/", Delete)
            .WithSummary("Remove the mail server; no alert is sent by e-mail until one is set again")
            .Produces(StatusCodes.Status204NoContent);
        mail.MapPost("/test", Test)
            .WithSummary("Send a test message to an address through the stored mail server")
            .Produces<MailTestDto>()
            .ProducesValidationProblem()
            .Produces<ErrorCodeDto>(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> Get(EqlioDbContext db, SecretProtector secrets, CancellationToken cancellationToken)
    {
        var settings = await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        return Results.Ok(MailSettingsDto.From(settings, secrets));
    }

    private static async Task<IResult> Update(
        MailSettingsRequest request, HttpContext context, EqlioDbContext db, SecretProtector secrets, TimeProvider time, CancellationToken cancellationToken)
    {
        if (!request.TryValidate(out var valid, out var errors))
        {
            return Results.ValidationProblem(errors);
        }

        var settings = await db.MailSettings.FirstOrDefaultAsync(cancellationToken);
        var hadPassword = settings?.PasswordCipher is not null;

        // A stored password is only sent to the server and user it was entered for.
        if (hadPassword && valid.Password is null &&
            (!string.Equals(settings!.Host, valid.Host, StringComparison.OrdinalIgnoreCase) || settings.UserName != valid.UserName))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["password"] = ["Enter the password again or remove it: a stored password is only sent to the server and user it was entered for."],
            });
        }

        if (valid.UserName is null && valid.Password is { Length: > 0 })
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["userName"] = ["Enter the user name the password belongs to."] });
        }

        if (settings is null)
        {
            settings = new MailSettings { Host = valid.Host, FromAddress = valid.FromAddress };
            db.MailSettings.Add(settings);
        }

        settings.Host = valid.Host;
        settings.Port = valid.Port;
        settings.Security = valid.Security;
        settings.UserName = valid.UserName;
        settings.FromAddress = valid.FromAddress;
        settings.FromName = valid.FromName;
        if (valid.Password is { } password)
        {
            settings.PasswordCipher = password.Length == 0 ? null : secrets.Protect(password, SecretProtector.MailPassword);
        }

        if (valid.UserName is null)
        {
            settings.PasswordCipher = null;
        }

        settings.UpdatedAt = time.GetUtcNow();
        db.Record(context, SecurityEventKind.MailSettingsChanged, valid.Password is null ? settings.Host : $"{settings.Host} (password changed)");
        await db.SaveChangesAsync(cancellationToken);
        return Results.Ok(MailSettingsDto.From(settings, secrets));
    }

    private static async Task<IResult> Delete(HttpContext context, EqlioDbContext db, CancellationToken cancellationToken)
    {
        if (await db.MailSettings.ExecuteDeleteAsync(cancellationToken) > 0)
        {
            db.Record(context, SecurityEventKind.MailSettingsDeleted);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> Test(
        MailTestRequest request,
        EqlioDbContext db,
        SecretProtector secrets,
        IMailSender sender,
        ILoggerFactory loggers,
        CancellationToken cancellationToken)
    {
        var to = request.To?.Trim() ?? string.Empty;
        if (!MailSettingsRequest.IsAddress(to))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["to"] = ["Enter an e-mail address."] });
        }

        var settings = await db.MailSettings.AsNoTracking().FirstOrDefaultAsync(cancellationToken);
        if (settings is null)
        {
            return Results.Conflict(new ErrorCodeDto("notConfigured"));
        }

        string? password = null;
        if (settings.PasswordCipher is { } cipher && (password = secrets.TryUnprotect(cipher, SecretProtector.MailPassword)) is null)
        {
            return Results.Ok(new MailTestDto(false, "The stored password cannot be read (the key ring was lost); enter it again."));
        }

        try
        {
            await sender.SendAsync(settings, password, AlertMail.Test(to, request.Language), cancellationToken);
            return Results.Ok(new MailTestDto(true, null));
        }
        catch (MailException exception)
        {
            loggers.CreateLogger(typeof(MailSettingsEndpoints)).LogWarning("A test message could not be sent: {Error}", exception.Message);
            return Results.Ok(new MailTestDto(false, exception.Message));
        }
    }
}

/// <param name="Language">The language of the test message: en, tr, de, fr, es, it, nl, pt or pl; English when left out.</param>
public record MailTestRequest(string? To, string? Language);

/// <param name="Error">Why the message could not be sent, in English; empty when it was.</param>
public record MailTestDto(bool Sent, string? Error);

/// <param name="Configured">A mail server is set; without one the other fields are empty and no e-mail is sent.</param>
/// <param name="Security">startTls, tls or none.</param>
/// <param name="HasPassword">A password is stored. The password itself is never sent back.</param>
/// <param name="PasswordUnreadable">A password is stored but cannot be decrypted (the key ring was lost); it must be entered again.</param>
public record MailSettingsDto(
    bool Configured,
    string? Host,
    int? Port,
    MailSecurity? Security,
    string? UserName,
    bool HasPassword,
    bool PasswordUnreadable,
    string? FromAddress,
    string? FromName,
    DateTimeOffset? UpdatedAt)
{
    public static MailSettingsDto From(MailSettings? settings, SecretProtector secrets) => settings is null
        ? new MailSettingsDto(false, null, null, null, null, false, false, null, null, null)
        : new MailSettingsDto(
            true,
            settings.Host,
            settings.Port,
            settings.Security,
            settings.UserName,
            settings.PasswordCipher is not null,
            settings.PasswordCipher is { } cipher && secrets.TryUnprotect(cipher, SecretProtector.MailPassword) is null,
            settings.FromAddress,
            settings.FromName,
            settings.UpdatedAt);
}

/// <summary>
/// The body of <c>PUT /api/settings/mail</c>. <see cref="Password"/> left out (or null) keeps the stored password, an
/// empty string removes it, any other value replaces it.
/// </summary>
/// <param name="Security">startTls (the default), tls or none.</param>
public record MailSettingsRequest(
    string? Host,
    int? Port,
    string? Security,
    string? UserName,
    string? Password,
    string? FromAddress,
    string? FromName)
{
    public static readonly IReadOnlyDictionary<string, MailSecurity> Securities = new Dictionary<string, MailSecurity>
    {
        ["startTls"] = MailSecurity.StartTls,
        ["tls"] = MailSecurity.Tls,
        ["none"] = MailSecurity.None,
    };

    public sealed record Valid(string Host, int Port, MailSecurity Security, string? UserName, string? Password, string FromAddress, string? FromName);

    public static bool IsAddress(string value) =>
        value.Length is > 0 and <= MailSettings.AddressMaxLength &&
        !value.Any(char.IsControl) &&
        MimeKit.MailboxAddress.TryParse(value, out var parsed) && parsed.Address == value && value.Contains('@');

    public bool TryValidate(out Valid valid, out Dictionary<string, string[]> errors)
    {
        errors = [];
        valid = null!;

        var host = Host?.Trim().TrimEnd('.') ?? string.Empty;
        if (host.Length == 0 || host.Length > MailSettings.HostMaxLength || Uri.CheckHostName(host.Trim('[', ']')) == UriHostNameType.Unknown)
        {
            errors["host"] = ["Enter the mail server's host name or address."];
        }

        var port = Port ?? 587;
        if (port is < 1 or > 65535)
        {
            errors["port"] = ["Use 1 to 65535."];
        }

        var security = MailSecurity.StartTls;
        if (Security is not null && !Securities.TryGetValue(Security.Trim(), out security))
        {
            errors["security"] = [$"Choose one of: {string.Join(", ", Securities.Keys)}."];
        }

        var userName = string.IsNullOrWhiteSpace(UserName) ? null : UserName.Trim();
        if (userName is { Length: > MailSettings.UserNameMaxLength } || (userName?.Any(char.IsControl) ?? false))
        {
            errors["userName"] = [$"Use at most {MailSettings.UserNameMaxLength} characters, without line breaks."];
        }

        if (Password is { Length: > MailSettings.PasswordMaxLength } || (Password?.Any(char.IsControl) ?? false))
        {
            errors["password"] = [$"Use at most {MailSettings.PasswordMaxLength} characters, without line breaks."];
        }

        var from = FromAddress?.Trim() ?? string.Empty;
        if (!IsAddress(from))
        {
            errors["fromAddress"] = ["Enter the sender's e-mail address."];
        }

        var fromName = string.IsNullOrWhiteSpace(FromName) ? null : FromName.Trim();
        if (fromName is { Length: > MailSettings.NameMaxLength } || (fromName?.Any(char.IsControl) ?? false))
        {
            errors["fromName"] = [$"Use at most {MailSettings.NameMaxLength} characters, without line breaks."];
        }

        if (errors.Count > 0)
        {
            return false;
        }

        valid = new Valid(host, port, security, userName, Password, from, fromName);
        return true;
    }
}
