using System.Net.Mime;
using backend_bicigo.Iam.Application.Errors;
using backend_bicigo.Iam.Application.Services;
using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Domain.Model.Commands;
using backend_bicigo.Iam.Interfaces.REST.Resources;
using backend_bicigo.Iam.Interfaces.REST.Transform;
using backend_bicigo.Shared.Application.Patterns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend_bicigo.Iam.Interfaces.REST;

/// <summary>
///     JWT tokens controller: POST /api/v1/tokens (StockIA equivalent: POST /api/v1/authentication/sign-in).
///     Verifies the BCrypt password and returns the user, its role and a JWT (claims sub, email, name, role).
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces(MediaTypeNames.Application.Json)]
public class TokensController(IUserCommandService userCommandService) : ControllerBase
{
    /// <summary>POST /tokens — sign in with e-mail/password and receive a JWT. Anonymous.</summary>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthenticatedUserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> CreateToken([FromBody] SignInResource resource, CancellationToken cancellationToken = default)
    {
        SignInCommand command;
        try
        {
            command = SignInCommandFromResourceAssembler.ToCommandFromResource(resource);
        }
        catch (ArgumentException)
        {
            return BadRequest("Invalid e-mail.");
        }

        var result = await userCommandService.Handle(command, cancellationToken);
        return result switch
        {
            Result<(User User, string Token), SignInError>.Success success
                => Ok(AuthenticatedUserResourceFromEntityAssembler.ToResourceFromEntity(success.Value.User, success.Value.Token)),
            Result<(User User, string Token), SignInError>.Failure failure
                => failure.Error switch
                {
                    SignInError.InvalidCredentials => Unauthorized("Invalid e-mail or password."),
                    _ => Unauthorized("Invalid e-mail or password.")
                },
            _ => Unauthorized("Invalid e-mail or password.")
        };
    }
}
