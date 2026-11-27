namespace backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;

/// <summary>
///     JWT token settings bound from configuration section "TokenSettings".
/// </summary>
public class TokenSettings
{
    /// <summary>Symmetric signing secret. Must be provided outside source control; minimum 32 bytes.</summary>
    public required string Secret { get; set; }
}
