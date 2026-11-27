using backend_bicigo.Iam.Application.Errors;
using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Domain.Model.Commands;
using backend_bicigo.Shared.Application.Patterns;

namespace backend_bicigo.Iam.Application.Services;

/// <summary>
///     Command service contract for User creation and JWT sign-in.
/// </summary>
public interface IUserCommandService
{
    /// <summary>Handles the registration command.</summary>
    /// <param name="command">The registration command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The created user or the error reason.</returns>
    Task<Result<User, CreateUserError>> Handle(RegisterUserCommand command, CancellationToken cancellationToken = default);

    /// <summary>Handles the sign-in command and issues a JWT.</summary>
    /// <param name="command">The sign-in command.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The user and token, or invalid credentials.</returns>
    Task<Result<(User User, string Token), SignInError>> Handle(SignInCommand command, CancellationToken cancellationToken = default);
}
