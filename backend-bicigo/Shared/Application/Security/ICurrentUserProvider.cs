namespace backend_bicigo.Shared.Application.Security;

/// <summary>
///     Identity of the current request (user and role), read from the JWT validated by the
///     JwtBearer middleware configured in Iam. Values are null on anonymous endpoints.
///     Mirror of StockIA's <c>CurrentUserProvider</c>, so any bounded context can use it.
/// </summary>
public interface ICurrentUserProvider
{
    /// <summary>The authenticated user, or null when the request is anonymous.</summary>
    AuthenticatedUser? Current { get; }

    /// <summary>Id of the authenticated user, or null.</summary>
    int? CurrentUserId => Current?.UserId;

    /// <summary>Role of the authenticated user, or null.</summary>
    string? CurrentRole => Current?.Role;

    /// <summary>True when the authenticated user is ADMIN.</summary>
    bool IsAdmin => Current?.IsAdmin ?? false;

    /// <summary>True when the authenticated user is ADMIN or OPERATOR.</summary>
    bool IsStaff => Current?.IsStaff ?? false;

    /// <summary>True when the authenticated user is <paramref name="userId"/> or is staff.</summary>
    /// <param name="userId">Owner of the resource.</param>
    bool IsSelfOrStaff(int userId) => Current is { } user && (user.UserId == userId || user.IsStaff);

    /// <summary>True when the authenticated user is <paramref name="userId"/> or is ADMIN.</summary>
    /// <param name="userId">Owner of the resource.</param>
    bool IsSelfOrAdmin(int userId) => Current is { } user && (user.UserId == userId || user.IsAdmin);
}
