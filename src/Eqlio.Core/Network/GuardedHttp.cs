using System.Net;
using System.Net.Sockets;

namespace Eqlio.Core.Network;

/// <summary>
/// HTTP handlers for requests to addresses a user entered (webhooks, issue trackers). The connection is made to exactly
/// the addresses <see cref="ScanTargetPolicy"/> checked, so a name cannot resolve to a public address for the check and
/// an internal one for the request. Redirects are not followed and no cookies are kept. Through the organisation's proxy
/// (<c>HTTPS_PROXY</c> …) the host is checked before and the proxy connects.
/// </summary>
public static class GuardedHttp
{
    /// <summary>A handler for one request to <paramref name="uri"/>, which <paramref name="decision"/> allowed.</summary>
    public static SocketsHttpHandler CreateHandler(ScanTargetPolicy policy, TargetDecision decision, Uri uri)
    {
        var proxy = policy.Outbound.For(uri.IdnHost, uri.Port, uri.Scheme == Uri.UriSchemeHttps);
        var handler = new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionLifetime = TimeSpan.Zero,
        };

        if (proxy is not null)
        {
            handler.UseProxy = true;
            handler.Proxy = new WebProxy(new Uri(proxy.GetLeftPart(UriPartial.Authority)))
            {
                Credentials = string.IsNullOrEmpty(proxy.UserInfo) ? null : Credentials(proxy.UserInfo),
            };
        }
        else
        {
            handler.UseProxy = false;
            var addresses = decision.Addresses;
            handler.ConnectCallback = (context, token) => ConnectAsync(addresses, context.DnsEndPoint.Port, token);
        }

        return handler;
    }

    /// <summary>A short reason a connection failed, without anything from the request.</summary>
    public static string Describe(HttpRequestException exception) =>
        exception.InnerException is SocketException socket ? socket.SocketErrorCode.ToString() :
        exception.InnerException?.Message ?? exception.Message;

    private static NetworkCredential Credentials(string userInfo)
    {
        var separator = userInfo.IndexOf(':');
        return separator < 0
            ? new NetworkCredential(Uri.UnescapeDataString(userInfo), string.Empty)
            : new NetworkCredential(Uri.UnescapeDataString(userInfo[..separator]), Uri.UnescapeDataString(userInfo[(separator + 1)..]));
    }

    private static async ValueTask<Stream> ConnectAsync(IPAddress[] addresses, int port, CancellationToken cancellationToken)
    {
        SocketException? last = null;
        foreach (var address in addresses)
        {
            var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            try
            {
                await socket.ConnectAsync(new IPEndPoint(address, port), cancellationToken);
                return new NetworkStream(socket, ownsSocket: true);
            }
            catch (SocketException exception)
            {
                socket.Dispose();
                last = exception;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        throw last ?? new SocketException((int)SocketError.HostNotFound);
    }
}
