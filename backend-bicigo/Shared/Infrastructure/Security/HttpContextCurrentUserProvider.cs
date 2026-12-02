using backend_bicigo.Shared.Application.Security;

namespace backend_bicigo.Shared.Infrastructure.Security;

/// <summary>
///     Reads the authenticated user from <see cref="HttpContext.User"/>, which the JwtBearer
///     middleware fills after validating the bearer token (mirror of StockIA's
///     <c>SecurityContextCurrentUserProvider</c>).
/// </summary>
/// <param name="httpContextAccessor">Accessor for the current HTTP context.</param>
public class HttpContextCurrentUserProvider(IHttpContextAccessor httpContextAccessor) : ICurrentUserProvider
{
    /// <inheritdoc />
    public AuthenticatedUser? Current
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;
            if (principal?.Identity?.IsAuthenticated != true) return null;
            return AuthenticatedUser.FromClaims(principal.Claims);
        }
    }
}
