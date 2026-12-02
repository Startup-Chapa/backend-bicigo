using System.Net.Mime;
using backend_bicigo.Iam.Application.Services;
using backend_bicigo.Iam.Domain.Model.Commands;
using backend_bicigo.Iam.Domain.Model.Queries;
using backend_bicigo.Iam.Domain.Model.ValueObjects;
using backend_bicigo.Iam.Domain.Repositories;
using backend_bicigo.Iam.Interfaces.REST.Resources;
using backend_bicigo.Iam.Interfaces.REST.Transform;
using backend_bicigo.Shared.Application.Security;
using backend_bicigo.Shared.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend_bicigo.Iam.Interfaces.REST;

/// <summary>
///     Users controller: POST /users, GET /users, GET /users/me, GET /users/{id}, PATCH /users/{id}, DELETE /users/{id}.
/// </summary>
/// <remarks>
///     Login is POST /api/v1/tokens. Authorization follows StockIA's UsersController:
///     <list type="bullet">
///         <item>POST /users (register) is anonymous and always creates a USER.</item>
///         <item>GET /users (all) is staff-only (ADMIN or OPERATOR); GET /users?email= is allowed for your own e-mail or staff.</item>
///         <item>GET/PATCH /users/{id}: yourself or staff. Changing a role requires ADMIN.</item>
///         <item>DELETE /users/{id}: yourself or ADMIN.</item>
///     </list>
/// </remarks>
[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
[Produces(MediaTypeNames.Application.Json)]
public class UsersController : ControllerBase
{
    private readonly IUserCommandService _commandService;
    private readonly IUserQueryService _queryService;
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserProvider _currentUser;
    private readonly ILogger<UsersController> _logger;

    /// <summary>Initializes a new instance of <see cref="UsersController"/>.</summary>
    public UsersController(
        IUserCommandService commandService,
        IUserQueryService queryService,
        IUserRepository userRepository,
        IUnitOfWork unitOfWork,
        ICurrentUserProvider currentUser,
        ILogger<UsersController> logger)
    {
        _commandService = commandService;
        _queryService = queryService;
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _logger = logger;
    }

    /// <summary>POST /users — register. Anonymous, same as learning-center-platform POST /api/v1/users.</summary>
    /// <param name="resource">The create payload.</param>
    [HttpPost]
    [AllowAnonymous]
    [ProducesResponseType(typeof(UserResource), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserResource resource)
    {
        RegisterUserCommand command;
        try
        {
            command = CreateUserCommandFromResourceAssembler.ToCommandFromResource(resource);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid create-user payload");
            return BadRequest("Invalid e-mail or plan.");
        }

        var result = await _commandService.Handle(command);
        return ActionResultFromCreateUserResultAssembler.ToActionResultFromCreateUserResult(
            result, this, nameof(GetUserById));
    }

    /// <summary>GET /users — all users (staff only); GET /users?email= — filtered array (own e-mail or staff).</summary>
    /// <param name="email">Optional e-mail filter.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<UserResource>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetUsers([FromQuery] string? email)
    {
        IEnumerable<UserResource> resources;
        if (string.IsNullOrWhiteSpace(email))
        {
            // Listing every user is restricted to staff (StockIA: GET /users is ADMIN-only).
            if (!_currentUser.IsStaff) return Forbid();
            var all = await _userRepository.ListAsync();
            resources = all.Select(UserResourceFromEntityAssembler.ToResourceFromEntity);
        }
        else
        {
            var isOwnEmail = string.Equals(email.Trim(), _currentUser.Current?.Email, StringComparison.OrdinalIgnoreCase);
            if (!isOwnEmail && !_currentUser.IsStaff) return Forbid();
            var filtered = await _queryService.Handle(new GetUsersByEmailQuery(email));
            resources = filtered.Select(UserResourceFromEntityAssembler.ToResourceFromEntity);
        }

        return Ok(resources);
    }

    /// <summary>GET /users/me — the user the bearer token was issued to (same as StockIA's /users/me).</summary>
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = _currentUser.CurrentUserId;
        if (userId is null) return Challenge();
        var user = await _queryService.Handle(new GetUserByIdQuery(userId.Value));
        if (user is null) return NotFound();
        return Ok(UserResourceFromEntityAssembler.ToResourceFromEntity(user));
    }

    /// <summary>GET /users/{id} — single user (yourself or staff).</summary>
    /// <param name="id">User id.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(UserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUserById(int id)
    {
        if (!_currentUser.IsSelfOrStaff(id)) return Forbid();
        var user = await _queryService.Handle(new GetUserByIdQuery(id));
        if (user is null) return NotFound();
        return Ok(UserResourceFromEntityAssembler.ToResourceFromEntity(user));
    }

    /// <summary>PATCH /users/{id} — partial update (updateProfile / balance / plan sync). Yourself or staff; role changes need ADMIN.</summary>
    /// <param name="id">User id.</param>
    /// <param name="resource">The patch payload.</param>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(typeof(UserResource), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserResource resource)
    {
        if (!_currentUser.IsSelfOrStaff(id)) return Forbid();

        var user = await _userRepository.FindByIdAsync(id);
        if (user is null) return NotFound();

        // Only an ADMIN can change a role (StockIA: PATCH /users/{id}/role is ADMIN-only).
        // Re-sending the current role is allowed, so frontend payloads that echo the whole user keep working.
        var changesRole = !string.IsNullOrWhiteSpace(resource.Role)
                          && !string.Equals(resource.Role.Trim(), user.Role, StringComparison.OrdinalIgnoreCase);
        if (changesRole && !_currentUser.IsAdmin) return Forbid();

        try
        {
            if (!string.IsNullOrWhiteSpace(resource.Email))
            {
                var email = new Email(resource.Email).Value; // validation (throws ArgumentException on bad e-mail)
                var owner = await _userRepository.FindByEmailFirstAsync(email);
                if (owner is not null && owner.Id != user.Id) return Conflict("Email already registered.");
            }

            user.ApplyUpdate(new UpdateUserCommand(
                Email: resource.Email,
                Username: resource.Username,
                PhoneNumber: resource.PhoneNumber,
                Plan: resource.Plan,
                Balance: resource.Balance,
                Role: resource.Role,
                Location: resource.Location));
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid update-user payload for user {UserId}", id);
            return BadRequest("Invalid e-mail or role.");
        }

        _userRepository.Update(user);
        await _unitOfWork.CompleteAsync();
        return Ok(UserResourceFromEntityAssembler.ToResourceFromEntity(user));
    }

    /// <summary>DELETE /users/{id} — yourself or ADMIN.</summary>
    /// <param name="id">User id.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteUser(int id)
    {
        if (!_currentUser.IsSelfOrAdmin(id)) return Forbid();
        var user = await _userRepository.FindByIdAsync(id);
        if (user is null) return NotFound();
        _userRepository.Remove(user);
        await _unitOfWork.CompleteAsync();
        return NoContent();
    }
}
