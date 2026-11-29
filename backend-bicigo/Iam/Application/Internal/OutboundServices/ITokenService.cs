using backend_bicigo.Iam.Domain.Model.Aggregates;

namespace backend_bicigo.Iam.Application.Internal.OutboundServices;

/// <summary>
///     JWT token outbound service.
/// </summary>
public interface ITokenService
{
    /// <summary>Generates a signed JWT for the user.</summary>
    string GenerateToken(User user);

    /// <summary>Validates a JWT and returns the user id claim, or null when invalid.</summary>
    Task<int?> ValidateToken(string token);
}
