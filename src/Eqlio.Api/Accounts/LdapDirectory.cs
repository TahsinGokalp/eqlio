using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Eqlio.Core.Accounts;
using Novell.Directory.Ldap;

namespace Eqlio.Api.Accounts;

/// <summary>Why a directory sign-in did not work.</summary>
public enum LdapFailure
{
    /// <summary>No entry, or more than one, matched the user filter; or the password was wrong. The user is told the same for all.</summary>
    InvalidCredentials,

    /// <summary>The account is turned off or locked in the directory.</summary>
    AccountDisabled,

    /// <summary>The directory could not be reached, refused the service account, or answered with an error.</summary>
    Directory,
}

/// <summary>A directory operation that did not work; the message is in English, for the owner and the server log.</summary>
public sealed class LdapDirectoryException(LdapFailure failure, string message, Exception? inner = null) : Exception(message, inner)
{
    public LdapFailure Failure { get; } = failure;
}

/// <summary>Everything needed to talk to the directory, with the service account's password decrypted.</summary>
public sealed record LdapConnectionSettings(
    string Host,
    int Port,
    LdapSecurity Security,
    bool VerifyCertificate,
    string? TrustedCertificate,
    string BindDn,
    string BindPassword,
    string SearchBase,
    string UserFilter,
    string EmailAttribute,
    string? NameAttribute,
    LdapGroupSource GroupSource,
    string GroupAttribute,
    string? GroupSearchBase,
    string GroupFilter)
{
    public static LdapConnectionSettings From(LdapSettings settings, string bindPassword) => new(
        settings.Host, settings.Port, settings.Security, settings.VerifyCertificate, settings.TrustedCertificate, settings.BindDn, bindPassword,
        settings.SearchBase, settings.UserFilter, settings.EmailAttribute, settings.NameAttribute, settings.GroupSource, settings.GroupAttribute,
        settings.GroupSearchBase, settings.GroupFilter);

    // The password stays out of logs and exception messages even when the record is printed.
    public override string ToString() => $"{Host}:{Port} ({Security})";
}

/// <param name="Id">A value that stays the same while the entry exists: <c>objectGUID</c>, <c>entryUUID</c> or, without either, the DN.</param>
/// <param name="Groups">For every group the DN as the directory gives it and its common name, so a mapping may use either.</param>
public sealed record LdapUser(string Dn, string Id, string? Email, string? Name, IReadOnlyList<string> Groups);

/// <summary>
/// Finds and checks users in an LDAP directory. Every call opens its own connection: the service account looks the
/// user up, the user's own bind checks the password, and the service account reads the groups. Nothing is cached.
/// </summary>
public class LdapDirectory(ILogger<LdapDirectory> logger)
{
    /// <summary>The longest user name accepted; longer input is refused without asking the directory.</summary>
    public const int UserNameMaxLength = 256;

    private const int MaxGroups = 1000;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    // Active Directory's bit for a turned off account in userAccountControl.
    private const int AccountDisable = 0x2;

    /// <summary>
    /// Checks <paramref name="password"/> for <paramref name="userName"/> and reads the user's entry and groups. An
    /// empty password is refused before anything is sent: a simple bind with a DN and no password is an
    /// "unauthenticated" bind that many servers accept without checking anything (RFC 4513, 5.1.2).
    /// </summary>
    public virtual async Task<LdapUser> AuthenticateAsync(
        LdapConnectionSettings settings, string userName, string password, CancellationToken cancellationToken)
    {
        if (!IsValidUserName(userName) || string.IsNullOrEmpty(password))
        {
            throw new LdapDirectoryException(LdapFailure.InvalidCredentials, "The user name or password is empty or not allowed.");
        }

        return await RunAsync(settings, async (connection, token) =>
        {
            var (entry, user) = await FindUserAsync(connection, settings, userName, token);
            try
            {
                await connection.BindAsync(entry.Dn, password, token);
            }
            catch (LdapException exception) when (exception.ResultCode == LdapException.InvalidCredentials)
            {
                // Active Directory names the reason in the message's "data" code: 533 turned off, 701 or 532 expired, 775 locked.
                throw IsDisabledInActiveDirectory(exception.LdapErrorMessage)
                    ? new LdapDirectoryException(LdapFailure.AccountDisabled, "The account is turned off, expired or locked in the directory.")
                    : new LdapDirectoryException(LdapFailure.InvalidCredentials, "The password is wrong.");
            }

            if (!connection.Bound)
            {
                throw new LdapDirectoryException(LdapFailure.InvalidCredentials, "The directory did not accept the password.");
            }

            // The user may not be allowed to read groups; the service account is.
            await connection.BindAsync(settings.BindDn, settings.BindPassword, token);
            return user with { Groups = await GroupsAsync(connection, settings, entry, userName, token) };
        }, cancellationToken);
    }

    /// <summary>
    /// Looks a user up with the service account, without their password, for the owner's "test a user" button.
    /// </summary>
    public virtual async Task<LdapUser> LookUpAsync(LdapConnectionSettings settings, string userName, CancellationToken cancellationToken)
    {
        if (!IsValidUserName(userName))
        {
            throw new LdapDirectoryException(LdapFailure.InvalidCredentials, "Enter a user name.");
        }

        return await RunAsync(settings, async (connection, token) =>
        {
            var (entry, user) = await FindUserAsync(connection, settings, userName, token);
            return user with { Groups = await GroupsAsync(connection, settings, entry, userName, token) };
        }, cancellationToken);
    }

    /// <summary>Connects, binds as the service account and reads the search base, for the owner's "test the connection" button.</summary>
    public virtual Task TestConnectionAsync(LdapConnectionSettings settings, CancellationToken cancellationToken) =>
        RunAsync<bool>(settings, async (connection, token) =>
        {
            try
            {
                await connection.ReadAsync(settings.SearchBase, ["objectClass"], token);
            }
            catch (LdapException exception) when (exception.ResultCode == LdapException.NoSuchObject)
            {
                throw new LdapDirectoryException(LdapFailure.Directory, $"The search base {settings.SearchBase} does not exist, or the service account cannot read it.");
            }

            return true;
        }, cancellationToken);

    public static bool IsValidUserName(string? userName) =>
        userName is { Length: > 0 and <= UserNameMaxLength } && !string.IsNullOrWhiteSpace(userName) && !userName.Any(char.IsControl);

    /// <summary>
    /// Escapes a value for use inside a search filter (RFC 4515): the characters that end or change an assertion
    /// (<c>( ) * \</c>) and NUL become <c>\XX</c>, so input such as <c>*)(uid=*</c> matches only itself.
    /// </summary>
    public static string EscapeFilterValue(string value)
    {
        var escaped = new StringBuilder(value.Length + 8);
        foreach (var c in value)
        {
            if (c is '(' or ')' or '*' or '\\' || char.IsControl(c))
            {
                // Control characters are below U+0100 except for a few above U+007F, which UTF-8 makes two bytes.
                foreach (var b in Encoding.UTF8.GetBytes([c]))
                {
                    escaped.Append('\\').Append(b.ToString("x2", System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            else
            {
                escaped.Append(c);
            }
        }

        return escaped.ToString();
    }

    /// <summary>Fills in the filter's placeholders with escaped values.</summary>
    public static string Filter(string template, string userName, string? dn = null)
    {
        var filter = template.Replace(LdapSettings.UserNamePlaceholder, EscapeFilterValue(userName), StringComparison.Ordinal);
        return dn is null ? filter : filter.Replace(LdapSettings.DnPlaceholder, EscapeFilterValue(dn), StringComparison.Ordinal);
    }

    /// <summary>The value of a DN's first component, for example <c>admins</c> for <c>CN=admins,OU=Groups,DC=example,DC=org</c>.</summary>
    public static string? FirstRdnValue(string dn)
    {
        var equals = dn.IndexOf('=');
        if (equals < 0)
        {
            return null;
        }

        var value = new StringBuilder();
        for (var i = equals + 1; i < dn.Length; i++)
        {
            var c = dn[i];
            if (c == '\\' && i + 1 < dn.Length)
            {
                var next = dn[i + 1];
                if (Uri.IsHexDigit(next) && i + 2 < dn.Length && Uri.IsHexDigit(dn[i + 2]))
                {
                    value.Append((char)Convert.ToByte(dn.Substring(i + 1, 2), 16));
                    i += 2;
                }
                else
                {
                    value.Append(next);
                    i++;
                }
            }
            else if (c is ',' or '+')
            {
                break;
            }
            else
            {
                value.Append(c);
            }
        }

        var text = value.ToString().Trim();
        return text.Length == 0 ? null : text;
    }

    private static bool IsDisabledInActiveDirectory(string? message) =>
        message is not null && (message.Contains("data 533", StringComparison.Ordinal)
            || message.Contains("data 532", StringComparison.Ordinal)
            || message.Contains("data 701", StringComparison.Ordinal)
            || message.Contains("data 775", StringComparison.Ordinal));

    private async Task<T> RunAsync<T>(
        LdapConnectionSettings settings, Func<LdapConnection, CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        var token = timeout.Token;

        var options = new LdapConnectionOptions()
            .ConfigureRemoteCertificateValidationCallback(CertificateCheck(settings));
        if (settings.Security == LdapSecurity.Ldaps)
        {
            options = options.UseSsl();
        }

        using var connection = new LdapConnection(options) { ConnectionTimeout = (int)Timeout.TotalMilliseconds };
        connection.Constraints = new LdapConstraints { TimeLimit = (int)Timeout.TotalMilliseconds, ReferralFollowing = false };
        try
        {
            await connection.ConnectAsync(settings.Host, settings.Port, token);
            if (settings.Security == LdapSecurity.StartTls)
            {
                await connection.StartTlsAsync(token);
            }

            if (string.IsNullOrEmpty(settings.BindPassword))
            {
                // An empty password would make the service account's bind anonymous, whatever the DN says.
                throw new LdapDirectoryException(LdapFailure.Directory, "The service account has no password.");
            }

            try
            {
                await connection.BindAsync(settings.BindDn, settings.BindPassword, token);
            }
            catch (LdapException exception) when (exception.ResultCode == LdapException.InvalidCredentials)
            {
                throw new LdapDirectoryException(LdapFailure.Directory, "The directory refused the service account's DN or password.", exception);
            }

            return await work(connection, token);
        }
        catch (LdapDirectoryException)
        {
            throw;
        }
        catch (LdapException exception)
        {
            logger.LogDebug(exception, "LDAP operation on {Server} failed", settings);
            throw new LdapDirectoryException(LdapFailure.Directory, Describe(exception), exception);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new LdapDirectoryException(LdapFailure.Directory, $"The directory at {settings.Host}:{settings.Port} did not answer in time.");
        }
        catch (Exception exception) when (exception is System.Net.Sockets.SocketException or IOException or System.Security.Authentication.AuthenticationException
            or InvalidOperationException)
        {
            logger.LogDebug(exception, "LDAP connection to {Server} failed", settings);
            throw new LdapDirectoryException(LdapFailure.Directory, $"The directory at {settings.Host}:{settings.Port} could not be reached: {Innermost(exception).Message}", exception);
        }
    }

    private static Exception Innermost(Exception exception)
    {
        while (exception.InnerException is { } inner)
        {
            exception = inner;
        }

        return exception;
    }

    private static string Describe(LdapException exception)
    {
        var detail = string.IsNullOrWhiteSpace(exception.LdapErrorMessage) ? exception.ResultCodeToString() : exception.LdapErrorMessage;
        return exception.ResultCode switch
        {
            LdapException.ConnectError or LdapException.ServerDown => $"The directory could not be reached: {detail}",
            LdapException.SslHandshakeFailed => $"The TLS connection failed; check the certificate and the trusted CA: {detail}",
            LdapException.FilterError => $"The directory did not accept the filter: {detail}",
            LdapException.ConfidentialityRequired or LdapException.StrongAuthRequired => $"The directory requires an encrypted connection: {detail}",
            _ => $"The directory answered with an error ({exception.ResultCodeToString()}): {detail}",
        };
    }

    private static System.Net.Security.RemoteCertificateValidationCallback CertificateCheck(LdapConnectionSettings settings)
    {
        X509Certificate2Collection? trusted = null;
        if (settings.TrustedCertificate is { Length: > 0 } pem)
        {
            trusted = [];
            trusted.ImportFromPem(pem);
        }

        return (_, certificate, chain, errors) =>
        {
            if (!settings.VerifyCertificate || errors == SslPolicyErrors.None)
            {
                return true;
            }

            // A wrong host name or a missing certificate is never accepted; only the chain may end at the trusted CA.
            if (trusted is not { Count: > 0 } || errors != SslPolicyErrors.RemoteCertificateChainErrors || certificate is null)
            {
                return false;
            }

            using var custom = new X509Chain();
            custom.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            custom.ChainPolicy.CustomTrustStore.AddRange(trusted);
            custom.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            if (chain is not null)
            {
                foreach (var element in chain.ChainElements.Skip(1))
                {
                    custom.ChainPolicy.ExtraStore.Add(element.Certificate);
                }
            }

            return custom.Build(certificate as X509Certificate2 ?? X509CertificateLoader.LoadCertificate(certificate.GetRawCertData()));
        };
    }

    private async Task<(LdapEntry Entry, LdapUser User)> FindUserAsync(
        LdapConnection connection, LdapConnectionSettings settings, string userName, CancellationToken token)
    {
        string[] attributes = ["objectGUID", "entryUUID", "userAccountControl", settings.EmailAttribute,
            .. settings.NameAttribute is { } nameField ? [nameField] : Array.Empty<string>(),
            .. settings.GroupSource == LdapGroupSource.Attribute ? [settings.GroupAttribute] : Array.Empty<string>()];
        var entries = await SearchAsync(connection, settings.SearchBase, Filter(settings.UserFilter, userName), attributes, 2, token);
        if (entries.Count != 1)
        {
            // None, or the filter is too wide: guessing which entry was meant could sign in the wrong person.
            if (entries.Count > 1)
            {
                logger.LogWarning("The LDAP user filter matched more than one entry for a user name; narrow it down.");
            }

            throw new LdapDirectoryException(LdapFailure.InvalidCredentials, entries.Count == 0
                ? "No user matches the user filter."
                : "More than one entry matches the user filter; it must find exactly one.");
        }

        var entry = entries[0];
        if (Text(entry, "userAccountControl") is { } control && int.TryParse(control, out var flags) && (flags & AccountDisable) != 0)
        {
            throw new LdapDirectoryException(LdapFailure.AccountDisabled, "The account is turned off in the directory.");
        }

        var id = Bytes(entry, "objectGUID") is { Length: 16 } guid
            ? "guid:" + new Guid(guid).ToString("D")
            : Text(entry, "entryUUID") is { Length: > 0 } uuid
                ? "uuid:" + uuid.ToLowerInvariant()
                : "dn:" + entry.Dn.ToLowerInvariant();
        var email = Text(entry, settings.EmailAttribute)?.Trim();
        var name = settings.NameAttribute is { } nameAttribute ? Text(entry, nameAttribute) : null;
        return (entry, new LdapUser(entry.Dn, id, email, name, []));
    }

    private async Task<IReadOnlyList<string>> GroupsAsync(
        LdapConnection connection, LdapConnectionSettings settings, LdapEntry user, string userName, CancellationToken token)
    {
        IEnumerable<string> dns = settings.GroupSource switch
        {
            LdapGroupSource.Attribute => user.TryGet(settings.GroupAttribute, out var attribute) ? attribute.StringValueArray : [],
            LdapGroupSource.Search => (await SearchAsync(
                connection, settings.GroupSearchBase ?? settings.SearchBase, Filter(settings.GroupFilter, userName, user.Dn), ["cn"], MaxGroups, token))
                .Select(entry => entry.Dn),
            _ => [],
        };

        var groups = new List<string>();
        foreach (var dn in dns.Take(MaxGroups))
        {
            groups.Add(dn);
            if (FirstRdnValue(dn) is { } cn)
            {
                groups.Add(cn);
            }
        }

        return groups.Distinct(StringComparer.Ordinal).ToList();
    }

    private static async Task<List<LdapEntry>> SearchAsync(
        LdapConnection connection, string searchBase, string filter, string[] attributes, int limit, CancellationToken token)
    {
        var constraints = new LdapSearchConstraints
        {
            MaxResults = limit,
            ServerTimeLimit = (int)Timeout.TotalSeconds,
            TimeLimit = (int)Timeout.TotalMilliseconds,
            ReferralFollowing = false,
        };
        var results = await connection.SearchAsync(searchBase, LdapConnection.ScopeSub, filter, attributes, false, constraints, token);
        var entries = new List<LdapEntry>();
        while (await results.HasMoreAsync(token))
        {
            try
            {
                entries.Add(await results.NextAsync(token));
            }
            catch (LdapReferralException)
            {
                // Active Directory adds references to other partitions (DomainDnsZones …) to searches at the domain's
                // root; they are not followed.
            }
            catch (LdapException exception) when (exception.ResultCode == LdapException.SizeLimitExceeded)
            {
                break;
            }

            if (entries.Count >= limit)
            {
                break;
            }
        }

        return entries;
    }

    private static string? Text(LdapEntry entry, string attribute) =>
        entry.TryGet(attribute, out var value) ? value.StringValue : null;

    private static byte[]? Bytes(LdapEntry entry, string attribute) =>
        entry.TryGet(attribute, out var value) ? value.ByteValue : null;
}
