namespace backend_bicigo.Iam.Application.Internal.OutboundServices;

/// <summary>
///     Password hashing outbound service (mirror of StockIA's <c>HashingService</c>).
/// </summary>
public interface IHashingService
{
    /// <summary>Hashes a plain-text password.</summary>
    /// <param name="password">Plain-text password.</param>
    /// <returns>The hash to store.</returns>
    string HashPassword(string password);

    /// <summary>Verifies a plain-text password against a stored hash.</summary>
    /// <param name="password">Plain-text password.</param>
    /// <param name="passwordHash">Stored hash.</param>
    /// <returns>True when they match; false otherwise (including a malformed hash).</returns>
    bool VerifyPassword(string password, string passwordHash);

    /// <summary>True when <paramref name="storedPassword"/> is already a hash produced by this service.</summary>
    /// <param name="storedPassword">Value stored in the password column.</param>
    bool IsHashed(string storedPassword);
}
