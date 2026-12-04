using Eqlio.Core.Flows;

namespace Eqlio.Scanner.Flows;

/// <summary>The flows one scan runs, with their secret values.</summary>
/// <param name="BaseUrl">The project's home address: paths of <c>goto</c> steps are on its site.</param>
/// <param name="SignIn">The project's sign-in flow, run before anything else; null without one.</param>
/// <param name="Journey">The journey a flow scan runs; null for other scans, and when a flow scan tries the sign-in flow.</param>
public sealed record FlowPlan(
    string BaseUrl,
    UserFlow? SignIn,
    FlowSecrets? SignInSecrets,
    UserFlow? Journey = null,
    FlowSecrets? JourneySecrets = null);
