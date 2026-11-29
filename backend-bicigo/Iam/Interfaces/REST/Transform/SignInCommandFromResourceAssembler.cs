using backend_bicigo.Iam.Domain.Model.Commands;
using backend_bicigo.Iam.Domain.Model.ValueObjects;
using backend_bicigo.Iam.Interfaces.REST.Resources;

namespace backend_bicigo.Iam.Interfaces.REST.Transform;

/// <summary>
///     Assembles a <see cref="SignInCommand"/> from a <see cref="SignInResource"/>.
/// </summary>
public static class SignInCommandFromResourceAssembler
{
    /// <summary>Assembles the command from the resource.</summary>
    public static SignInCommand ToCommandFromResource(SignInResource resource)
    {
        _ = new Email(resource.Email); // validation (throws ArgumentException on bad e-mail)
        return new SignInCommand(resource.Email.Trim().ToLowerInvariant(), resource.Password);
    }
}
