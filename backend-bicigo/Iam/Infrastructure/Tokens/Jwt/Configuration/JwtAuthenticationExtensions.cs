using System.Text;
using backend_bicigo.Iam.Application.Internal.OutboundServices;
using backend_bicigo.Iam.Infrastructure.Hashing.BCrypt.Services;
using backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Services;
using backend_bicigo.Shared.Application.Security;
using backend_bicigo.Shared.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;

namespace backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;

/// <summary>
///     Wires JWT authentication and role authorization for BiciGO. .NET equivalent of StockIA's
///     WebSecurityConfiguration + BearerAuthorizationRequestFilter: the JwtBearer middleware reads
///     "Authorization: Bearer &lt;token&gt;", validates it with the same rules as <see cref="TokenService"/>
///     and fills HttpContext.User (with its role) so <c>[Authorize(Roles = ...)]</c> works.
///     401 and 403 answer with problem details.
/// </summary>
public static class JwtAuthenticationExtensions
{
    /// <summary>Registers token settings, token/hashing services, JwtBearer authentication and authorization.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">Application configuration.</param>
    /// <exception cref="InvalidOperationException">When the secret is missing, shorter than 32 bytes, or the expiration is not positive.</exception>
    public static IServiceCollection AddIamJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(TokenSettings.SectionName);
        var settings = section.Get<TokenSettings>() ?? new TokenSettings();

        // Fail fast, like StockIA's TokenServiceImpl constructor.
        if (string.IsNullOrWhiteSpace(settings.Secret))
            throw new InvalidOperationException(
                "TokenSettings:Secret is required. Set the TokenSettings__Secret environment variable (or user-secrets) outside source control.");
        if (Encoding.UTF8.GetByteCount(settings.Secret) < TokenSettings.MinimumSecretBytes)
            throw new InvalidOperationException(
                $"TokenSettings:Secret must be at least {TokenSettings.MinimumSecretBytes} bytes for HS256.");
        if (settings.ExpirationInDays <= 0)
            throw new InvalidOperationException("TokenSettings:ExpirationInDays must be greater than 0.");

        services.Configure<TokenSettings>(section);

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<IHashingService, HashingService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserProvider, HttpContextCurrentUserProvider>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                // Keep the short claim names (sub, email, name, role) instead of the long ClaimTypes URIs,
                // so RoleClaimType "role" matches and [Authorize(Roles = "ADMIN")] works.
                options.MapInboundClaims = false;
                options.TokenValidationParameters = TokenService.CreateValidationParameters(settings);
                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        // Replace the empty 401 with a problem details body (same as StockIA).
                        context.HandleResponse();
                        await WriteProblemAsync(context.Response, StatusCodes.Status401Unauthorized, "Unauthorized",
                            "A valid bearer token is required. Sign in with POST /api/v1/tokens.");
                    },
                    OnForbidden = context => WriteProblemAsync(context.Response, StatusCodes.Status403Forbidden, "Forbidden",
                        "Your role does not allow this operation.")
                };
            });

        services.AddAuthorization();

        return services;
    }

    private static async Task WriteProblemAsync(HttpResponse response, int status, string title, string detail)
    {
        if (response.HasStarted) return;
        response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = response.HttpContext.Request.Path
        };
        await response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
    }
}
