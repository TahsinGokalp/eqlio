using System.Text.RegularExpressions;
using Eqlio.Core.Scans;

namespace Eqlio.Core.Flows;

/// <summary>Limits of user flows and the checks of their steps.</summary>
public static partial class FlowRules
{
    public const int MaxFlowsPerProject = 20;
    public const int MaxSteps = 50;
    public const int NameMaxLength = 100;
    public const int StateMaxLength = 100;
    public const int TextMaxLength = 1000;
    public const int TargetMaxLength = 300;
    public const int MaxWaitMilliseconds = 30_000;
    public const int MaxSecrets = 10;
    public const int SecretNameMaxLength = 50;
    public const int SecretValueMaxLength = 1000;

    /// <summary>How long a step waits for its element, or for a page it opens to load.</summary>
    public const int StepTimeoutMs = 15_000;

    /// <summary>The ARIA roles a target can name (WAI-ARIA 1.2 and the roles browsers expose for HTML elements).</summary>
    public static readonly IReadOnlySet<string> Roles = new HashSet<string>(StringComparer.Ordinal)
    {
        "alert", "alertdialog", "application", "article", "banner", "blockquote", "button", "caption", "cell",
        "checkbox", "code", "columnheader", "combobox", "complementary", "contentinfo", "definition", "deletion",
        "dialog", "directory", "document", "emphasis", "feed", "figure", "form", "generic", "grid", "gridcell",
        "group", "heading", "img", "insertion", "link", "list", "listbox", "listitem", "log", "main", "marquee",
        "math", "meter", "menu", "menubar", "menuitem", "menuitemcheckbox", "menuitemradio", "navigation", "none",
        "note", "option", "paragraph", "presentation", "progressbar", "radio", "radiogroup", "region", "row",
        "rowgroup", "rowheader", "scrollbar", "search", "searchbox", "separator", "slider", "spinbutton", "status",
        "strong", "subscript", "superscript", "switch", "tab", "table", "tablist", "tabpanel", "term", "textbox",
        "time", "timer", "toolbar", "tooltip", "tree", "treegrid", "treeitem",
    };

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_-]*$")]
    private static partial Regex SecretNamePattern();

    /// <summary>A secret's name: a letter, then letters, digits, <c>_</c> and <c>-</c>.</summary>
    public static bool IsSecretName(string name) => name.Length <= SecretNameMaxLength && SecretNamePattern().IsMatch(name);

    /// <summary>
    /// The address a <c>goto</c> step opens: an absolute http or https address, or a path on the project's site
    /// (starting with <c>/</c>). Null when it is neither.
    /// </summary>
    public static string? Resolve(string? url, string baseUrl)
    {
        var value = url?.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (value.StartsWith('/') && !value.StartsWith("//", StringComparison.Ordinal))
        {
            return Uri.TryCreate(new Uri(baseUrl), value, out var relative) && ScanUrl.TryNormalize(relative.AbsoluteUri, out var resolved)
                ? resolved
                : null;
        }

        return ScanUrl.TryNormalize(value, out var absolute) ? absolute : null;
    }

    /// <summary>
    /// Checks the steps of a flow of <paramref name="kind"/> and returns them cleaned (trimmed, empty fields left
    /// out), adding errors per field (<c>steps[2].target</c>, …).
    /// </summary>
    public static List<FlowStep> Validate(
        UserFlowKind kind,
        IReadOnlyList<FlowStep?>? steps,
        IReadOnlyCollection<string> secretNames,
        Dictionary<string, string[]> errors)
    {
        var cleaned = new List<FlowStep>();
        if (steps is null || steps.Count == 0)
        {
            errors["steps"] = ["Add at least one step."];
            return cleaned;
        }

        if (steps.Count > MaxSteps)
        {
            errors["steps"] = [$"Use at most {MaxSteps} steps."];
            return cleaned;
        }

        var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < steps.Count; index++)
        {
            var key = $"steps[{index}]";
            var step = steps[index];
            var action = step?.Action?.Trim().ToLowerInvariant() ?? string.Empty;
            if (step is null || !FlowAction.All.Contains(action))
            {
                errors[$"{key}.action"] = [$"Choose one of: {string.Join(", ", FlowAction.All)}."];
                continue;
            }

            if (index == 0 && action != FlowAction.Goto)
            {
                errors[$"{key}.action"] = ["The first step opens an address (goto)."];
            }

            FlowTarget? target = null;
            if (action is FlowAction.Click or FlowAction.Fill or FlowAction.Select || (action == FlowAction.Wait && step.Target is not null))
            {
                target = ValidateTarget(step.Target, $"{key}.target", errors);
            }

            var clean = new FlowStep(action, target);
            switch (action)
            {
                case FlowAction.Goto:
                    var url = step.Url?.Trim();
                    if (string.IsNullOrEmpty(url) || url.Length > ScanUrl.MaxLength ||
                        (!(url.StartsWith('/') && !url.StartsWith("//", StringComparison.Ordinal)) && !ScanUrl.TryNormalize(url, out _)))
                    {
                        errors[$"{key}.url"] = ["Enter a full http or https address, or a path on the site starting with /."];
                    }

                    clean = clean with { Url = url };
                    break;
                case FlowAction.Fill:
                    var secret = Blank(step.Secret);
                    var text = step.Text;
                    if (secret is not null && text is not null)
                    {
                        errors[$"{key}.text"] = ["Type either a text or a secret, not both."];
                    }
                    else if (secret is not null)
                    {
                        if (!secretNames.Contains(secret))
                        {
                            errors[$"{key}.secret"] = ["Choose one of the flow's secrets."];
                        }

                        clean = clean with { Secret = secret };
                    }
                    else if (text is null)
                    {
                        errors[$"{key}.text"] = ["Enter the text to type, or choose a secret."];
                    }
                    else if (text.Length > TextMaxLength)
                    {
                        errors[$"{key}.text"] = [$"Use at most {TextMaxLength} characters."];
                    }
                    else
                    {
                        clean = clean with { Text = text };
                    }

                    break;
                case FlowAction.Select:
                    var option = Blank(step.Option);
                    if (option is null || option.Length > TargetMaxLength)
                    {
                        errors[$"{key}.option"] = [$"Enter the option's label or value, with at most {TargetMaxLength} characters."];
                    }

                    clean = clean with { Option = option };
                    break;
                case FlowAction.Wait:
                    if (step.Target is null && step.Milliseconds is null)
                    {
                        errors[$"{key}.milliseconds"] = ["Wait for an element or for a number of milliseconds."];
                    }
                    else if (step.Target is not null && step.Milliseconds is not null)
                    {
                        errors[$"{key}.milliseconds"] = ["Wait for an element or for a time, not both."];
                    }
                    else if (step.Milliseconds is { } milliseconds && milliseconds is < 1 or > MaxWaitMilliseconds)
                    {
                        errors[$"{key}.milliseconds"] = [$"Wait 1 to {MaxWaitMilliseconds} milliseconds."];
                    }

                    clean = clean with { Milliseconds = step.Target is null ? step.Milliseconds : null };
                    break;
                case FlowAction.Scan:
                    var state = Blank(step.State);
                    if (kind == UserFlowKind.SignIn)
                    {
                        errors[$"{key}.action"] = ["A sign-in flow only signs in; add scan steps to a journey."];
                    }
                    else if (state is null || state.Length > StateMaxLength)
                    {
                        errors[$"{key}.state"] = [$"Name the page state, with at most {StateMaxLength} characters."];
                    }
                    else if (!states.Add(state))
                    {
                        errors[$"{key}.state"] = ["Each page state has a name of its own."];
                    }

                    clean = clean with { State = state };
                    break;
            }

            cleaned.Add(clean);
        }

        if (kind == UserFlowKind.Journey && !cleaned.Any(step => step.Action == FlowAction.Scan) && !errors.Keys.Any(k => k.StartsWith("steps", StringComparison.Ordinal)))
        {
            errors["steps"] = ["Add at least one scan step, which checks the page as it is then."];
        }

        return cleaned;
    }

    private static FlowTarget? ValidateTarget(FlowTarget? target, string key, Dictionary<string, string[]> errors)
    {
        var role = Blank(target?.Role)?.ToLowerInvariant();
        var name = Blank(target?.Name);
        var label = Blank(target?.Label);
        var css = Blank(target?.Css);
        var ways = new[] { role, label, css }.Count(value => value is not null);
        if (ways != 1)
        {
            errors[key] = ["Find the element by a role (and name), a label or a CSS selector: exactly one of them."];
            return null;
        }

        if (role is not null && !Roles.Contains(role))
        {
            errors[$"{key}.role"] = ["Choose an ARIA role, such as button, link or textbox."];
        }

        if (name is not null && role is null)
        {
            errors[$"{key}.name"] = ["A name goes with a role."];
        }

        foreach (var (field, value) in new[] { ("name", name), ("label", label), ("css", css) })
        {
            if (value is { Length: > TargetMaxLength })
            {
                errors[$"{key}.{field}"] = [$"Use at most {TargetMaxLength} characters."];
            }
        }

        return new FlowTarget(role, role is null ? null : name, label, css);
    }

    private static string? Blank(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
