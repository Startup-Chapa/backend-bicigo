using System.Security.Cryptography;
using System.Text;
using backend_bicigo.Iam.Application.Errors;
using backend_bicigo.Iam.Application.Internal.OutboundServices;
using backend_bicigo.Iam.Application.Services;
using backend_bicigo.Iam.Domain.Model.Aggregates;
using backend_bicigo.Iam.Domain.Model.Commands;
using backend_bicigo.Iam.Domain.Repositories;
using backend_bicigo.Shared.Application.Patterns;
using backend_bicigo.Shared.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace backend_bicigo.Iam.Application.Internal.CommandServices;

/// <summary>
///     Application service handling user registration, duplicate-e-mail detection, and JWT sign-in.
///     Passwords are stored as BCrypt hashes (same as StockIA's UserCommandServiceImpl).
/// </summary>
/// <param name="userRepository">Repository for user data.</param>
/// <param name="unitOfWork">Unit of work for transaction scope.</param>
/// <param name="logger">Logger for diagnostics.</param>
/// <param name="tokenService">JWT token service.</param>
/// <param name="hashingService">Password hashing service (BCrypt).</param>
public class UserCommandService(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ILogger<UserCommandService> logger,
    ITokenService tokenService,
    IHashingService hashingService) : IUserCommandService
{
    /// <inheritdoc />
    public async Task<Result<User, CreateUserError>> Handle(RegisterUserCommand command, CancellationToken cancellationToken = default)
    {
        var existing = await userRepository.FindByEmailFirstAsync(command.Email, cancellationToken);
        if (existing is not null)
        {
            logger.LogWarning("Duplicate user e-mail rejected: {Email}", command.Email);
            return new Result<User, CreateUserError>.Failure(CreateUserError.DuplicateEmail);
        }

        try
        {
            // Never persist the plain-text password.
            var user = new User(command with { Password = hashingService.HashPassword(command.Password) });
            await userRepository.AddAsync(user, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);
            return new Result<User, CreateUserError>.Success(user);
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid arguments while creating user: {Email}", command.Email);
            return new Result<User, CreateUserError>.Failure(CreateUserError.InvalidEmail);
        }
        catch (DbUpdateException ex) when (IsDuplicateKeyViolation(ex))
        {
            logger.LogWarning(ex, "Duplicate key violation creating user: {Email}", command.Email);
            return new Result<User, CreateUserError>.Failure(CreateUserError.DuplicateEmail);
        }
        catch (DbUpdateException ex)
        {
            logger.LogError(ex, "Database update failed creating user: {Email}", command.Email);
            return new Result<User, CreateUserError>.Failure(CreateUserError.UnexpectedError);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unexpected error creating user: {Email}", command.Email);
            return new Result<User, CreateUserError>.Failure(CreateUserError.UnexpectedError);
        }
    }

    /// <inheritdoc />
    public async Task<Result<(User User, string Token), SignInError>> Handle(SignInCommand command, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.FindByEmailFirstAsync(command.Email, cancellationToken);
        if (user is null || !await VerifyPasswordAsync(user, command.Password, cancellationToken))
            return new Result<(User User, string Token), SignInError>.Failure(SignInError.InvalidCredentials);

        var token = tokenService.GenerateToken(user);
        return new Result<(User User, string Token), SignInError>.Success((user, token));
    }

    /// <summary>
    ///     Verifies the password with BCrypt. Rows created before hashing was added still hold plain text:
    ///     they are compared in constant time and, when they match, re-hashed so the next sign-in uses BCrypt.
    ///     This keeps existing accounts working without a manual data migration.
    /// </summary>
    private async Task<bool> VerifyPasswordAsync(User user, string password, CancellationToken cancellationToken)
    {
        if (hashingService.IsHashed(user.Password))
            return hashingService.VerifyPassword(password, user.Password);

        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(password), Encoding.UTF8.GetBytes(user.Password)))
            return false;

        try
        {
            user.UpdatePassword(hashingService.HashPassword(password));
            userRepository.Update(user);
            await unitOfWork.CompleteAsync(cancellationToken);
            logger.LogInformation("Legacy plain-text password re-hashed with BCrypt for user {UserId}", user.Id);
        }
        catch (DbUpdateException ex)
        {
            // The credentials are valid; failing to upgrade the stored value must not block the sign-in.
            logger.LogWarning(ex, "Could not re-hash legacy password for user {UserId}", user.Id);
        }

        return true;
    }

    private static bool IsDuplicateKeyViolation(DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (!string.Equals(current.GetType().Name, "MySqlException", StringComparison.Ordinal)) continue;
            var numberProperty = current.GetType().GetProperty("Number");
            if (numberProperty?.PropertyType == typeof(int)
                && numberProperty.GetValue(current) is int errorCode
                && errorCode == 1062) return true;
        }
        return false;
    }
}
