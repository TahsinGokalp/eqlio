using Eqlio.Core.Flows;
using Microsoft.Playwright;

namespace Eqlio.Tests.Flows;

public sealed class FlowRulesTests
{
    [Fact]
    public void Every_role_a_target_may_name_is_one_the_browser_library_finds_by_role()
    {
        var missing = FlowRules.Roles.Where(role => !Enum.TryParse<AriaRole>(role, ignoreCase: true, out _)).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void Steps_are_checked_and_cleaned()
    {
        var errors = new Dictionary<string, string[]>();
        var steps = FlowRules.Validate(
            UserFlowKind.Journey,
            [
                new FlowStep(" GOTO ", Url: " /apply "),
                new FlowStep("fill", new FlowTarget(Label: " Name "), Text: "Ada"),
                new FlowStep("fill", new FlowTarget(Label: "Password"), Secret: "password"),
                new FlowStep("click", new FlowTarget(Role: "Button", Name: "Next")),
                new FlowStep("select", new FlowTarget(Css: "#plan"), Option: "Pro"),
                new FlowStep("wait", Milliseconds: 500),
                new FlowStep("scan", State: " Step 1 "),
            ],
            ["password"],
            errors);

        Assert.Empty(errors);
        Assert.Equal("goto", steps[0].Action);
        Assert.Equal("/apply", steps[0].Url);
        Assert.Equal("Name", steps[1].Target!.Label);
        Assert.Equal("button", steps[3].Target!.Role);
        Assert.Equal("Step 1", steps[6].State);
    }

    [Theory]
    [InlineData("click", "steps[1].target")]
    [InlineData("fill", "steps[1].target")]
    [InlineData("select", "steps[1].target")]
    [InlineData("wait", "steps[1].milliseconds")]
    [InlineData("scan", "steps[1].state")]
    [InlineData("eval", "steps[1].action")]
    public void A_step_without_what_its_action_needs_is_refused(string action, string key)
    {
        var errors = new Dictionary<string, string[]>();
        FlowRules.Validate(UserFlowKind.Journey, [new FlowStep("goto", Url: "/"), new FlowStep(action), new FlowStep("scan", State: "End")], [], errors);
        Assert.Contains(key, errors.Keys);
    }

    [Fact]
    public void Flows_start_with_an_address_journeys_scan_and_sign_in_flows_do_not()
    {
        var errors = new Dictionary<string, string[]>();
        FlowRules.Validate(UserFlowKind.Journey, [new FlowStep("click", new FlowTarget(Css: "a"))], [], errors);
        Assert.Contains("steps[0].action", errors.Keys);

        errors.Clear();
        FlowRules.Validate(UserFlowKind.Journey, [new FlowStep("goto", Url: "https://example.org/")], [], errors);
        Assert.Contains("steps", errors.Keys);

        errors.Clear();
        FlowRules.Validate(UserFlowKind.SignIn, [new FlowStep("goto", Url: "/login"), new FlowStep("scan", State: "Form")], [], errors);
        Assert.Contains("steps[1].action", errors.Keys);
    }

    [Fact]
    public void Targets_name_exactly_one_way_and_secrets_must_exist()
    {
        var errors = new Dictionary<string, string[]>();
        FlowRules.Validate(
            UserFlowKind.Journey,
            [
                new FlowStep("goto", Url: "javascript:alert(1)"),
                new FlowStep("click", new FlowTarget(Role: "button", Css: "#a")),
                new FlowStep("click", new FlowTarget(Role: "not-a-role")),
                new FlowStep("fill", new FlowTarget(Label: "PIN"), Secret: "pin"),
                new FlowStep("fill", new FlowTarget(Label: "PIN"), Text: "1", Secret: "pin"),
                new FlowStep("wait", Milliseconds: 60_000),
                new FlowStep("scan", State: "A"),
                new FlowStep("scan", State: "a"),
            ],
            [],
            errors);

        Assert.Contains("steps[0].url", errors.Keys);
        Assert.Contains("steps[1].target", errors.Keys);
        Assert.Contains("steps[2].target.role", errors.Keys);
        Assert.Contains("steps[3].secret", errors.Keys);
        Assert.Contains("steps[4].text", errors.Keys);
        Assert.Contains("steps[5].milliseconds", errors.Keys);
        Assert.Contains("steps[7].state", errors.Keys);
    }

    [Theory]
    [InlineData("/account", "https://example.org/base/", "https://example.org/account")]
    [InlineData("https://other.example.org/x", "https://example.org/", "https://other.example.org/x")]
    [InlineData("//evil.example.org/x", "https://example.org/", null)]
    [InlineData("file:///etc/passwd", "https://example.org/", null)]
    public void Addresses_are_absolute_or_paths_on_the_site(string url, string baseUrl, string? expected) =>
        Assert.Equal(expected, FlowRules.Resolve(url, baseUrl));
}
