using System.Text;
using backend_bicigo.Iam.Application.Internal.OutboundServices;
using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;
using backend_bicigo.Shared.Application.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Services;

/// <summary>
///     Issues and validates JWTs (HS256). Claims: sub (user id), email, name and role
///     (USER / OPERATOR / ADMIN) — same contract as StockIA's TokenServiceImpl.
///     No issuer/audience and no refresh tokens (same scope as StockIA and learning-center-platform).
/// </summary>
public class TokenService(IOptions<TokenSettings> tokenSettings) : ITokenService
{
    private readonly TokenSettings _tokenSettings = tokenSettings.Value;

    /// <summary>
    ///     Validation rules shared by this service and the JwtBearer middleware, so a token is
    ///     validated exactly the same way everywhere.
    /// </summary>
    /// <param name="settings">Token settings.</param>
    public static TokenValidationParameters CreateValidationParameters(TokenSettings settings) => new()
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = CreateSigningKey(settings),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        RequireExpirationTime = true,
        ClockSkew = TimeSpan.Zero,
        NameClaimType = BiciGoClaimNames.Name,
        RoleClaimType = BiciGoClaimNames.Role
    };

    /// <inheritdoc />
    public string GenerateToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var now = DateTime.UtcNow;
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Claims = new Dictionary<string, object>
            {
                [BiciGoClaimNames.UserId] = user.Id.ToString(),
                [BiciGoClaimNames.Email] = user.Email,
                [BiciGoClaimNames.Name] = user.Username,
                [BiciGoClaimNames.Role] = user.Role
            },
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddDays(_tokenSettings.ExpirationInDays),
            SigningCredentials = new SigningCredentials(CreateSigningKey(_tokenSettings), SecurityAlgorithms.HmacSha256)
        };

        return new JsonWebTokenHandler().CreateToken(tokenDescriptor);
    }

    /// <inheritdoc />
    public async Task<AuthenticatedUser?> ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, CreateValidationParameters(_tokenSettings));
        return result.IsValid ? AuthenticatedUser.FromClaims(result.ClaimsIdentity.Claims) : null;
    }

    private static SymmetricSecurityKey CreateSigningKey(TokenSettings settings) =>
        new(Encoding.UTF8.GetBytes(settings.Secret));
}
