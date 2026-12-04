using Microsoft.AspNetCore.Identity;

namespace Eqlio.Core.Accounts;

/// <summary>
/// The role table ASP.NET Core Identity expects. Eqlio does not use it: a user's role is <see cref="EqlioUser.Role"/>,
/// one value per user, read on every request.
/// </summary>
public class EqlioRole : IdentityRole<Guid>;
