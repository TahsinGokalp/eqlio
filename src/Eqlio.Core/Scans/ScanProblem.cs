using System.Text.Json.Serialization;

namespace Eqlio.Core.Scans;

/// <summary>
/// Why a scan or a page went wrong, as a code and named values, so the interface can show it in its own language.
/// <see cref="Message"/> gives the same in English, for logs and for the older text fields.
/// </summary>
/// <param name="Code">One of <see cref="ScanProblemCode"/>.</param>
/// <param name="Args">Values the text refers to by name, such as <c>host</c> or <c>status</c>.</param>
public sealed record ScanProblem(string Code, IReadOnlyDictionary<string, string>? Args = null)
{
    /// <summary>The longest detail kept from a browser or network message.</summary>
    public const int DetailMaxLength = 500;

    /// <summary>The problem in English.</summary>
    [JsonIgnore]
    public string Message => Code switch
    {
        ScanProblemCode.InvalidUrl => "The address is not a valid URL.",
        ScanProblemCode.UnsupportedScheme => "Only http and https addresses can be scanned.",
        ScanProblemCode.NoHost => "The address has no host name.",
        ScanProblemCode.LocalHost => $"{Arg("host")} refers to this server and cannot be scanned.",
        ScanProblemCode.HostNotFound => $"The host name {Arg("host")} could not be found.",
        ScanProblemCode.PrivateAddress =>
            $"{HostAndAddress()} is a private or internal network address and cannot be scanned. " +
            $"An administrator can allow it with the {Arg("setting")} setting.",
        ScanProblemCode.Download => "The address starts a download instead of showing a page.",
        ScanProblemCode.Timeout => $"The page did not finish loading within {Arg("seconds")} seconds.",
        ScanProblemCode.NoResponse => "The page did not answer.",
        ScanProblemCode.NetworkError => $"The page could not be loaded: {Arg("detail")}",
        ScanProblemCode.CheckFailed => "The page could not be checked.",
        ScanProblemCode.HttpStatus => $"The page answered with HTTP status {Arg("status")}.",
        ScanProblemCode.NotHtml => "The address is not an HTML page.",
        ScanProblemCode.NotHtmlType => $"The address is not an HTML page ({Arg("type")}).",
        ScanProblemCode.OffSite => $"The address redirected to another site: {Arg("url")}",
        ScanProblemCode.Duplicate => $"The address redirected to {Arg("url")}, which this scan checks already.",
        ScanProblemCode.RobotsDisallowed => "The site's robots.txt does not allow this address.",
        ScanProblemCode.RobotsUnreadable => "robots.txt could not be read, so no page is scanned.",
        ScanProblemCode.RobotsStatus => $"robots.txt could not be read (HTTP status {Arg("status")}), so no page is scanned.",
        ScanProblemCode.InternalError => "The scan stopped because of an internal error.",
        ScanProblemCode.Interrupted =>
            $"The scan was interrupted {Arg("count")} times, for example by worker restarts, and was not resumed again.",
        ScanProblemCode.NoPageScanned => "No page could be scanned.",
        ScanProblemCode.SignInRejected =>
            $"The site did not accept the project's sign-in details: {Arg("url")} answered with HTTP status {Arg("status")}.",
        ScanProblemCode.SignInRedirected =>
            $"The site did not accept the project's sign-in details: {Arg("url")} led to the sign-in page {Arg("signInUrl")}.",
        ScanProblemCode.SessionLostStatus =>
            $"The session ended during the scan: {Arg("url")} answered with HTTP status {Arg("status")}, and so did the start page. " +
            "Pages checked until then keep their results. If a link signs out, add it to the exclude patterns.",
        ScanProblemCode.SessionLostRedirect =>
            $"The session ended during the scan: {Arg("url")} led to the sign-in page {Arg("signInUrl")}, and so did the start page. " +
            "Pages checked until then keep their results. If a link signs out, add it to the exclude patterns.",
        ScanProblemCode.CredentialsUnreadable =>
            "The project's sign-in details could not be read, for example because the key ring was lost. Enter them again.",
        ScanProblemCode.SignInPage => $"The address leads to the site's sign-in page ({Arg("url")}), which is not scanned.",
        ScanProblemCode.FlowStepFailed => $"The flow \"{Arg("flow")}\" stopped at step {Arg("step")} ({Arg("action")}).",
        ScanProblemCode.FlowNotFound => "The flow was deleted before the scan ran.",
        ScanProblemCode.FlowSecretsUnreadable =>
            "The flow's secret values could not be read, for example because the key ring was lost. Enter them again.",
        ScanProblemCode.FlowSecretMissing => $"The secret {Arg("name")} has no value. Enter it in the flow.",
        ScanProblemCode.FlowSecretOrigin =>
            $"The secret would be typed into {Arg("url")}, which is not on the site it was saved for ({Arg("origin")}).",
        ScanProblemCode.FlowElementNotFound => $"No element was found for {Arg("target")} within {Arg("seconds")} seconds.",
        ScanProblemCode.FlowElementAmbiguous => $"{Arg("count")} elements were found for {Arg("target")}; describe one of them more closely.",
        ScanProblemCode.FlowOptionNotFound => $"The list has no option \"{Arg("option")}\".",
        ScanProblemCode.FlowActionFailed => $"The step could not be done: {Arg("detail")}",
        _ => Args?.GetValueOrDefault("detail") ?? $"Unknown problem ({Code}).",
    };

    private string Arg(string name) => Args?.GetValueOrDefault(name) ?? string.Empty;

    private string HostAndAddress() =>
        Args?.GetValueOrDefault("address") is { Length: > 0 } address ? $"{Arg("host")} ({address})" : Arg("host");

    public static ScanProblem Of(string code) => new(code);

    public static ScanProblem Of(string code, params (string Name, object Value)[] args) =>
        new(code, args.ToDictionary(
            arg => arg.Name,
            arg => Convert.ToString(arg.Value, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty));
}

/// <summary>A viewport after the first that a page could not be checked in, and why.</summary>
public sealed record ViewportProblem(string Viewport, ScanProblem Problem);

/// <summary>The codes of <see cref="ScanProblem"/>. The web interface translates each of them.</summary>
public static class ScanProblemCode
{
    // The scanner may not reach the address.
    public const string InvalidUrl = "invalidUrl";
    public const string UnsupportedScheme = "unsupportedScheme";
    public const string NoHost = "noHost";
    public const string LocalHost = "localHost";
    public const string HostNotFound = "hostNotFound";
    public const string PrivateAddress = "privateAddress";

    // Loading the page.
    public const string Download = "download";
    public const string Timeout = "timeout";
    public const string NoResponse = "noResponse";
    public const string NetworkError = "networkError";
    public const string CheckFailed = "checkFailed";
    public const string HttpStatus = "httpStatus";
    public const string NotHtml = "notHtml";
    public const string NotHtmlType = "notHtmlType";

    // Crawling.
    public const string OffSite = "offSite";
    public const string Duplicate = "duplicate";
    public const string RobotsDisallowed = "robotsDisallowed";
    public const string RobotsUnreadable = "robotsUnreadable";
    public const string RobotsStatus = "robotsStatus";

    // The scan as a whole.
    public const string InternalError = "internalError";
    public const string Interrupted = "interrupted";
    public const string NoPageScanned = "noPageScanned";

    // Sites that need signing in.
    public const string SignInRejected = "signInRejected";
    public const string SignInRedirected = "signInRedirected";
    public const string SessionLostStatus = "sessionLostStatus";
    public const string SessionLostRedirect = "sessionLostRedirect";
    public const string CredentialsUnreadable = "credentialsUnreadable";
    public const string SignInPage = "signInPage";

    // User flows.
    public const string FlowStepFailed = "flowStepFailed";
    public const string FlowNotFound = "flowNotFound";
    public const string FlowSecretsUnreadable = "flowSecretsUnreadable";
    public const string FlowSecretMissing = "flowSecretMissing";
    public const string FlowSecretOrigin = "flowSecretOrigin";
    public const string FlowElementNotFound = "flowElementNotFound";
    public const string FlowElementAmbiguous = "flowElementAmbiguous";
    public const string FlowOptionNotFound = "flowOptionNotFound";
    public const string FlowActionFailed = "flowActionFailed";

    /// <summary>Every code, for tests that check each one is translated.</summary>
    public static readonly IReadOnlyList<string> All =
    [
        InvalidUrl, UnsupportedScheme, NoHost, LocalHost, HostNotFound, PrivateAddress,
        Download, Timeout, NoResponse, NetworkError, CheckFailed, HttpStatus, NotHtml, NotHtmlType,
        OffSite, Duplicate, RobotsDisallowed, RobotsUnreadable, RobotsStatus,
        InternalError, Interrupted, NoPageScanned,
        SignInRejected, SignInRedirected, SessionLostStatus, SessionLostRedirect, CredentialsUnreadable, SignInPage,
        FlowStepFailed, FlowNotFound, FlowSecretsUnreadable, FlowSecretMissing, FlowSecretOrigin,
        FlowElementNotFound, FlowElementAmbiguous, FlowOptionNotFound, FlowActionFailed,
    ];
}
