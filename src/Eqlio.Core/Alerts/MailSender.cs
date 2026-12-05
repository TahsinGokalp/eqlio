using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Eqlio.Core.Alerts;

/// <summary>A message to send: one subject, a plain-text and an HTML body with the same content.</summary>
/// <param name="Headers">Extra headers, for example <c>List-Unsubscribe</c>.</param>
public sealed record MailMessage(IReadOnlyList<string> To, string Subject, string Text, string Html, string Language)
{
    public IReadOnlyDictionary<string, string> Headers { get; init; } = new Dictionary<string, string>();
}

/// <summary>Sends e-mail through the installation's mail server.</summary>
public interface IMailSender
{
    /// <summary>Sends <paramref name="message"/>; throws <see cref="MailException"/> with a reason a person can act on.</summary>
    Task SendAsync(MailSettings settings, string? password, MailMessage message, CancellationToken cancellationToken);
}

/// <summary>Why a message could not be sent, in English, without the password or the message.</summary>
public sealed class MailException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>Sends through SMTP with MailKit. Certificates are checked as usual; a STARTTLS server must offer it.</summary>
public sealed class SmtpMailSender : IMailSender
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    public async Task SendAsync(MailSettings settings, string? password, MailMessage message, CancellationToken cancellationToken)
    {
        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(string.IsNullOrWhiteSpace(settings.FromName) ? "Eqlio" : settings.FromName, settings.FromAddress));
        foreach (var to in message.To)
        {
            mime.To.Add(MailboxAddress.Parse(to));
        }

        mime.Subject = message.Subject;
        mime.Headers.Add(HeaderId.ContentLanguage, message.Language);
        // Automatic messages: out-of-office replies should not answer them.
        mime.Headers.Add("Auto-Submitted", "auto-generated");
        foreach (var (name, value) in message.Headers)
        {
            mime.Headers.Add(name, value);
        }

        mime.Body = new BodyBuilder { TextBody = message.Text, HtmlBody = message.Html }.ToMessageBody();

        using var client = new SmtpClient { Timeout = (int)Timeout.TotalMilliseconds };
        var options = settings.Security switch
        {
            MailSecurity.Tls => SecureSocketOptions.SslOnConnect,
            MailSecurity.None => SecureSocketOptions.None,
            _ => SecureSocketOptions.StartTls,
        };

        try
        {
            await client.ConnectAsync(settings.Host, settings.Port, options, cancellationToken);
            if (!string.IsNullOrEmpty(settings.UserName))
            {
                await client.AuthenticateAsync(settings.UserName, password ?? string.Empty, cancellationToken);
            }

            await client.SendAsync(new MailKit.SendRequest(mime), cancellationToken);
            await client.DisconnectAsync(true, cancellationToken);
        }
        catch (AuthenticationException exception)
        {
            throw new MailException("The mail server did not accept the user name and password.", exception);
        }
        catch (SslHandshakeException exception)
        {
            throw new MailException("The secure connection to the mail server failed; check the port and the security setting.", exception);
        }
        catch (SmtpCommandException exception)
        {
            throw new MailException($"The mail server refused the message ({(int)exception.StatusCode}): {exception.Message}", exception);
        }
        catch (SmtpProtocolException exception)
        {
            throw new MailException("The mail server answered in an unexpected way: " + exception.Message, exception);
        }
        catch (NotSupportedException exception)
        {
            throw new MailException("The mail server does not support what the settings ask for: " + exception.Message, exception);
        }
        catch (Exception exception) when (exception is System.Net.Sockets.SocketException or IOException or TimeoutException)
        {
            throw new MailException("Could not reach the mail server: " + exception.Message, exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new MailException("The mail server did not answer in time.", exception);
        }
    }
}
