using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Infrastructure;
using SocialNetwork.Models;
using SocialNetwork.Models.Api;
using SocialNetwork.Repositories;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers.Api;

/// <summary>
/// REST API for users. A user is one person: a profile plus the account they sign in with
/// (kept together by <see cref="PeopleService"/>). Reading is open to everyone. A signed-in
/// user changes only their own profile; the site administrator adds, changes and deletes anyone.
/// </summary>
[ApiController]
[Route("api/users")]
[Tags("Users")]
[Produces("application/json")]
public class UsersApiController : ControllerBase
{
    private readonly IUserRepository _users;
    private readonly AccessService _access;
    private readonly PeopleService _people;

    public UsersApiController(IUserRepository users, AccessService access, PeopleService people)
    {
        _users = users;
        _access = access;
        _people = people;
    }

    /// <summary>Returns all users, optionally filtered by name, email or city.</summary>
    /// <param name="search">Text to look for in first name, last name, email or city.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll([FromQuery] string? search)
    {
        var users = await _users.GetAllAsync(search);
        return Ok(users.Select(u => u.ToDto()));
    }

    /// <summary>Returns one user with the groups the user belongs to.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDetailsDto>> Get(int id)
    {
        var user = await _users.GetWithGroupsAsync(id);
        return user == null ? NotFoundProblem(id) : user.ToDetailsDto();
    }

    /// <summary>Adds a person: profile + account with the User role (site administrator only).</summary>
    [HttpPost]
    [Authorize(Roles = Roles.Admin)]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(UserCreateRequest request)
    {
        if (await _people.EmailTakenAsync(request.Email))
        {
            return EmailConflict(request.Email);
        }

        var user = new User();
        request.ApplyTo(user);
        var errors = await _people.CreateAsync(user, request.Password);
        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                ModelState.AddModelError(nameof(request.Password), error);
            }

            return ValidationProblem(ModelState);
        }

        return CreatedAtAction(nameof(Get), new { id = user.Id }, user.ToDto());
    }

    /// <summary>Replaces all editable fields of a user (own profile, or any profile for the site administrator).</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(int id, UserRequest request)
    {
        var user = await _users.FindAsync(id);
        if (user == null)
        {
            return NotFoundProblem(id);
        }

        if (!AccessService.CanEditProfile(await _access.CurrentAsync(), id))
        {
            return this.Denied("You can change only your own profile.");
        }

        if (await _people.EmailTakenAsync(request.Email, id))
        {
            return EmailConflict(request.Email);
        }

        request.ApplyTo(user);
        await _users.SaveChangesAsync();
        await _people.SyncAccountAsync(user); // the login email and name follow the profile

        var updated = await _users.GetWithGroupsAsync(id);
        return updated!.ToDto();
    }

    /// <summary>Deletes a person: account, profile, memberships and messages (site administrator only, not yourself).</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await _users.ExistsAsync(id))
        {
            return NotFoundProblem(id);
        }

        if (!AccessService.CanDeleteProfile(await _access.CurrentAsync(), id))
        {
            return this.Denied("You cannot delete yourself.");
        }

        await _people.DeleteAsync(id);
        return NoContent();
    }

    private ObjectResult NotFoundProblem(int id)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found", detail: $"There is no user with id {id}.");

    private ObjectResult EmailConflict(string email)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already used",
            detail: $"A user with the email {email.Trim()} already exists.");
}
