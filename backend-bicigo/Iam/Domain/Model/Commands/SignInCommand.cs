namespace backend_bicigo.Iam.Domain.Model.Commands;

/// <summary>
///     Command to sign in and issue a JWT (POST /api/v1/tokens).
/// </summary>
/// <param name="Email">User e-mail (unique, case-insensitive).</param>
/// <param name="Password">Plain-text password input; verified against the stored hash.</param>
public record SignInCommand(string Email, string Password);
