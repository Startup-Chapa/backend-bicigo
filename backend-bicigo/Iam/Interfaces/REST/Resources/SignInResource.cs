using System.ComponentModel.DataAnnotations;

namespace backend_bicigo.Iam.Interfaces.REST.Resources;

/// <summary>
///     Sign-in request payload for POST /api/v1/tokens.
/// </summary>
public sealed class SignInResource
{
    /// <summary>User e-mail (unique).</summary>
    [Required(ErrorMessage = "RequiredEmail")]
    [EmailAddress(ErrorMessage = "InvalidEmail")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Plain-text password input; verified against the stored hash.</summary>
    [Required(ErrorMessage = "RequiredPassword")]
    public string Password { get; set; } = string.Empty;
}
