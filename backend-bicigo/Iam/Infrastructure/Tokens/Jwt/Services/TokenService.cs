using System.Security.Claims;
using System.Text;
using backend_bicigo.Iam.Application.Internal.OutboundServices;
using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Services;

/// <summary>
///     JWT token service. Same scope as learning-center-platform:
///     HS256, sid + name claims, 7-day expiry, no issuer/audience, no roles, no refresh tokens.
/// </summary>
public class TokenService(IOptions<TokenSettings> tokenSettings) : ITokenService
{
    private readonly TokenSettings _tokenSettings = tokenSettings.Value;

    /// <inheritdoc />
    public string GenerateToken(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var key = Encoding.UTF8.GetBytes(_tokenSettings.Secret);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.Sid, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.Username)
            }),
            Expires = DateTime.UtcNow.AddDays(7),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
        };

        return new JsonWebTokenHandler().CreateToken(tokenDescriptor);
    }

    /// <inheritdoc />
    public async Task<int?> ValidateToken(string token)
    {
        if (string.IsNullOrEmpty(token)) return null;

        var tokenHandler = new JsonWebTokenHandler();
        var key = Encoding.UTF8.GetBytes(_tokenSettings.Secret);

        try
        {
            var tokenValidationResult = await tokenHandler.ValidateTokenAsync(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = false,
                ValidateAudience = false,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            });

            if (!tokenValidationResult.IsValid) return null;

            var jwtToken = (JsonWebToken)tokenValidationResult.SecurityToken;
            var sid = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Sid)?.Value;
            return int.TryParse(sid, out var userId) ? userId : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
