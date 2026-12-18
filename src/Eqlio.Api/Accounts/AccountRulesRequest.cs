using Eqlio.Core.Accounts;

namespace Eqlio.Api.Accounts;

/// <summary>Checks the account rules both single sign-on settings share (see <see cref="ISingleSignOnAccountRules"/>).</summary>
public static class AccountRulesRequest
{
    /// <param name="claimField">The request field that names the group claim or attribute, for the error.</param>
    /// <param name="claimMaxLength">The longest claim or attribute name allowed.</param>
    public static (SingleSignOnSignUp SignUp, List<string> Domains, string? GroupClaim, List<SingleSignOnRoleMapping> Mappings) Validate(
        string? signUpText,
        IReadOnlyList<string>? allowedDomains,
        string? groupClaim,
        IReadOnlyList<SingleSignOnRoleMappingRequest>? roleMappings,
        string claimField,
        Dictionary<string, string[]> errors,
        int claimMaxLength = SingleSignOnSettings.ClaimMaxLength)
    {
        var signUps = SingleSignOnSettingsRequest.SignUps;
        var signUp = SingleSignOnSignUp.Closed;
        if (signUpText is not null && !signUps.TryGetValue(signUpText.Trim(), out signUp))
        {
            errors["signUp"] = [$"Choose one of: {string.Join(", ", signUps.Keys)}."];
        }

        var domains = (allowedDomains ?? []).Select(d => d?.Trim().TrimStart('@').TrimEnd('.').ToLowerInvariant() ?? string.Empty)
            .Where(d => d.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (domains.Count > SingleSignOnSettings.MaxDomains || domains.Any(d => d.Length > 253 || Uri.CheckHostName(d) != UriHostNameType.Dns || !d.Contains('.')))
        {
            errors["allowedDomains"] = [$"Enter up to {SingleSignOnSettings.MaxDomains} domain names, such as example.org."];
        }
        else if (signUp == SingleSignOnSignUp.AllowedDomains && domains.Count == 0)
        {
            errors["allowedDomains"] = ["Enter at least one domain."];
        }

        var claim = string.IsNullOrWhiteSpace(groupClaim) ? null : groupClaim.Trim();
        if ((claim is not null && claim.Length > claimMaxLength) || (claim?.Any(c => char.IsControl(c) || char.IsWhiteSpace(c)) ?? false))
        {
            errors[claimField] = [$"Use at most {claimMaxLength} characters, without spaces."];
        }

        var mappings = new List<SingleSignOnRoleMapping>();
        foreach (var mapping in roleMappings ?? [])
        {
            var value = mapping.Value?.Trim() ?? string.Empty;
            if (value.Length is 0 or > SingleSignOnSettings.ClaimMaxLength || value.Any(char.IsControl)
                || mapping.Role is not (UserRole.Viewer or UserRole.Member or UserRole.Admin))
            {
                errors["roleMappings"] = ["Each mapping needs a group or role value and one of the roles viewer, member or admin; owners are made in Eqlio only."];
                break;
            }

            mappings.Add(new SingleSignOnRoleMapping { Value = value, Role = mapping.Role.Value });
        }

        if (mappings.Count > SingleSignOnSettings.MaxRoleMappings)
        {
            errors["roleMappings"] = [$"Use at most {SingleSignOnSettings.MaxRoleMappings} mappings."];
        }
        else if (mappings.Count > 0 && claim is null)
        {
            errors[claimField] = ["Enter the claim or attribute that carries the groups or roles."];
        }

        return (signUp, domains, claim, mappings);
    }
}
