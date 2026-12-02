using backend_bicigo.Iam.Application.Internal.OutboundServices;
using BCryptNet = BCrypt.Net.BCrypt;

namespace backend_bicigo.Iam.Infrastructure.Hashing.BCrypt.Services;

/// <summary>
///     BCrypt implementation of <see cref="IHashingService"/> (package BCrypt.Net-Next).
///     Same algorithm as StockIA (Spring's BCryptPasswordEncoder) and learning-center-platform.
/// </summary>
public class HashingService : IHashingService
{
    /// <inheritdoc />
    public string HashPassword(string password)
    {
        ArgumentException.ThrowIfNullOrEmpty(password);
        return BCryptNet.HashPassword(password);
    }

    /// <inheritdoc />
    public bool VerifyPassword(string password, string passwordHash)
    {
        if (string.IsNullOrEmpty(password) || !IsHashed(passwordHash)) return false;
        try
        {
            return BCryptNet.Verify(password, passwordHash);
        }
        catch (global::BCrypt.Net.SaltParseException)
        {
            return false;
        }
    }

    /// <inheritdoc />
    public bool IsHashed(string storedPassword) =>
        !string.IsNullOrEmpty(storedPassword)
        && storedPassword.Length == 60
        && (storedPassword.StartsWith("$2a$", StringComparison.Ordinal)
            || storedPassword.StartsWith("$2b$", StringComparison.Ordinal)
            || storedPassword.StartsWith("$2y$", StringComparison.Ordinal));
}
