using Microsoft.AspNetCore.Identity;

namespace Eqlio.Core.Accounts;

/// <summary>
/// A role. Every account currently has the same rights; the table exists so roles can be added later
/// without reshaping the account model.
/// </summary>
public class EqlioRole : IdentityRole<Guid>;
