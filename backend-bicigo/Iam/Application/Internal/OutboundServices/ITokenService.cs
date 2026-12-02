using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Shared.Application.Security;

namespace backend_bicigo.Iam.Application.Internal.OutboundServices;

/// <summary>
///     JWT token outbound service (mirror of StockIA's <c>TokenService</c>).
/// </summary>
public interface ITokenService
{
    /// <summary>Generates a signed JWT for the user (claims: sub, email, name, role).</summary>
    string GenerateToken(User user);

    /// <summary>Validates a JWT and returns the user it was issued to, or null when invalid or expired.</summary>
    Task<AuthenticatedUser?> ValidateToken(string token);
}
