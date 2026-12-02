namespace backend_bicigo.Iam.Interfaces.REST.Resources;

/// <summary>
///     Response payload for successful JWT issuance. Password is never included.
/// </summary>
public sealed class AuthenticatedUserResource
{
    /// <summary>Server id.</summary>
    public int Id { get; set; }

    /// <summary>User e-mail.</summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>Role USER|OPERATOR|ADMIN (also inside the token as the "role" claim).</summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>Signed JWT bearer token. Send it as "Authorization: Bearer &lt;token&gt;".</summary>
    public string Token { get; set; } = string.Empty;
}
