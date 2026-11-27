namespace backend_bicigo.Iam.Interfaces.REST.Resources;

/// <summary>
///     Response payload for successful JWT issuance. Password/PasswordHash are never included.
/// </summary>
public sealed class AuthenticatedUserResource
{
    /// <summary>Server id.</summary>
    public int Id { get; set; }

    /// <summary>User e-mail.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Signed JWT bearer token.</summary>
    public string Token { get; set; } = string.Empty;
}
