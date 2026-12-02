namespace backend_bicigo.Iam.Domain.Model.ValueObjects;

/// <summary>
///     User role value object (USER | OPERATOR | ADMIN). Equivalent of StockIA's <c>UserRole</c> enum;
///     kept as a string so the existing "role" column needs no migration.
///     The constants can be used in <c>[Authorize(Roles = ...)]</c>.
/// </summary>
public sealed record UserRole
{
    /// <summary>Regular rider.</summary>
    public const string User = "USER";

    /// <summary>Fleet operator (staff).</summary>
    public const string Operator = "OPERATOR";

    /// <summary>Administrator (full access).</summary>
    public const string Admin = "ADMIN";

    /// <summary>Comma-separated staff roles for <c>[Authorize(Roles = UserRole.Staff)]</c>.</summary>
    public const string Staff = Admin + "," + Operator;

    /// <summary>Initializes a <see cref="UserRole"/>.</summary>
    /// <param name="value">USER, OPERATOR or ADMIN (case-insensitive).</param>
    /// <exception cref="ArgumentException">Thrown for unsupported values.</exception>
    public UserRole(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Role cannot be null or empty.", nameof(value));
        var normalized = value.Trim().ToUpperInvariant();
        if (normalized is not (User or Operator or Admin))
            throw new ArgumentException($"Unsupported role '{value}'. Expected USER, OPERATOR or ADMIN.", nameof(value));
        Value = normalized;
    }

    /// <summary>Normalized role name.</summary>
    public string Value { get; }

    /// <inheritdoc />
    public override string ToString() => Value;
}
