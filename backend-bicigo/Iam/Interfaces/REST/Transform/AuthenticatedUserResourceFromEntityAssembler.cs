using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Interfaces.REST.Resources;

namespace backend_bicigo.Iam.Interfaces.REST.Transform;

/// <summary>
///     Assembles an <see cref="AuthenticatedUserResource"/> from a user and JWT.
/// </summary>
public static class AuthenticatedUserResourceFromEntityAssembler
{
    /// <summary>Assembles the authenticated-user resource. Password is not included.</summary>
    public static AuthenticatedUserResource ToResourceFromEntity(User entity, string token) => new()
    {
        Id = entity.Id,
        Email = entity.Email,
        Username = entity.Username,
        Role = entity.Role,
        Token = token
    };
}
