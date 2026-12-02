using System.Security.Claims;

namespace backend_bicigo.Shared.Application.Security;

/// <summary>
///     Names of the claims written into every BiciGO JWT. They are the contract between Iam
///     (which issues the token) and every bounded context that reads the authenticated user.
///     Short JWT names are used (same as StockIA: sub, email, role) so the frontend can decode them.
/// </summary>
public static class BiciGoClaimNames
{
    /// <summary>User id (JWT "sub").</summary>
    public const string UserId = "sub";

    /// <summary>User e-mail.</summary>
    public const string Email = "email";

    /// <summary>Display name (username).</summary>
    public const string Name = "name";

    /// <summary>Role: USER | OPERATOR | ADMIN.</summary>
    public const string Role = "role";
}

/// <summary>
///     Principal extracted from a validated JWT (mirror of StockIA's <c>AuthenticatedUser</c>).
/// </summary>
/// <param name="UserId">User id.</param>
/// <param name="Email">User e-mail.</param>
/// <param name="Username">Display name.</param>
/// <param name="Role">USER | OPERATOR | ADMIN (null for tokens issued before roles were added).</param>
public sealed record AuthenticatedUser(int UserId, string? Email, string? Username, string? Role)
{
    /// <summary>Role name of administrators.</summary>
    public const string AdminRole = "ADMIN";

    /// <summary>Role name of fleet operators.</summary>
    public const string OperatorRole = "OPERATOR";

    /// <summary>True when the user is an administrator.</summary>
    public bool IsAdmin => string.Equals(Role, AdminRole, StringComparison.Ordinal);

    /// <summary>True when the user is staff (ADMIN or OPERATOR).</summary>
    public bool IsStaff => IsAdmin || string.Equals(Role, OperatorRole, StringComparison.Ordinal);

    /// <summary>
    ///     Builds the principal from token claims. Returns null when there is no valid user id.
    ///     Falls back to the legacy <see cref="ClaimTypes.Sid"/> claim so tokens issued before this
    ///     change keep identifying the user until they expire.
    /// </summary>
    /// <param name="claims">Claims of the validated token.</param>
    public static AuthenticatedUser? FromClaims(IEnumerable<Claim> claims)
    {
        var list = claims as IList<Claim> ?? claims.ToList();

        string? Find(string type) => list.FirstOrDefault(c => c.Type == type)?.Value;

        var rawId = Find(BiciGoClaimNames.UserId) ?? Find(ClaimTypes.Sid) ?? Find(ClaimTypes.NameIdentifier);
        if (!int.TryParse(rawId, out var userId)) return null;

        return new AuthenticatedUser(
            userId,
            Find(BiciGoClaimNames.Email) ?? Find(ClaimTypes.Email),
            Find(BiciGoClaimNames.Name) ?? Find(ClaimTypes.Name),
            Find(BiciGoClaimNames.Role) ?? Find(ClaimTypes.Role));
    }
}
