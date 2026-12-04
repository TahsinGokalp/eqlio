namespace Eqlio.Core.Alerts;

/// <summary>How the connection to the mail server is secured.</summary>
public enum MailSecurity
{
    /// <summary>Upgraded with STARTTLS; refused if the server does not offer it. Usually port 587.</summary>
    StartTls,

    /// <summary>TLS from the first byte. Usually port 465.</summary>
    Tls,

    /// <summary>Not encrypted; only for a relay on a trusted network.</summary>
    None,
}

/// <summary>
/// The mail server alerts are sent through (one per installation). A single row; without it, nothing is sent by
/// e-mail and the interface hides the e-mail settings of projects.
/// </summary>
public class MailSettings
{
    public const int SingletonId = 1;
    public const int HostMaxLength = 255;
    public const int UserNameMaxLength = 320;
    public const int PasswordMaxLength = 1024;
    public const int AddressMaxLength = 320;
    public const int NameMaxLength = 100;

    /// <summary>Always <see cref="SingletonId"/>.</summary>
    public int Id { get; set; } = SingletonId;

    public required string Host { get; set; }

    public int Port { get; set; } = 587;

    public MailSecurity Security { get; set; } = MailSecurity.StartTls;

    /// <summary>The user name to sign in with; empty when the server takes mail without signing in.</summary>
    public string? UserName { get; set; }

    /// <summary>The password, encrypted with <see cref="Ai.SecretProtector"/>; null when there is none.</summary>
    public string? PasswordCipher { get; set; }

    /// <summary>The sender's address.</summary>
    public required string FromAddress { get; set; }

    /// <summary>The sender's display name; "Eqlio" when empty.</summary>
    public string? FromName { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
