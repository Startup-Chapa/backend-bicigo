namespace backend_bicigo.Iam.Infrastructure.Tokens.Jwt.Configuration;

/// <summary>
///     JWT token settings bound from configuration section "TokenSettings"
///     (StockIA equivalent: authorization.jwt.secret / authorization.jwt.expiration.days).
/// </summary>
public class TokenSettings
{
    /// <summary>Configuration section name.</summary>
    public const string SectionName = "TokenSettings";

    /// <summary>Minimum secret size in bytes for HS256.</summary>
    public const int MinimumSecretBytes = 32;

    /// <summary>
    ///     Symmetric signing secret (HS256). Must be provided outside source control
    ///     (env var <c>TokenSettings__Secret</c> or user-secrets); minimum 32 bytes.
    /// </summary>
    public string Secret { get; set; } = string.Empty;

    /// <summary>Token lifetime in days (env var <c>TokenSettings__ExpirationInDays</c>). Default 7, same as StockIA.</summary>
    public int ExpirationInDays { get; set; } = 7;
}
