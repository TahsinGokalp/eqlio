using Microsoft.AspNetCore.Identity;

namespace Eqlio.Core.Accounts;

/// <summary>A local user account. Sign-in uses the e-mail address, which is also the user name.</summary>
public class EqlioUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }
}
