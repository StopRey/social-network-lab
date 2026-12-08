using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Models;
using SocialNetwork.Models.Api;
using SocialNetwork.Repositories;

namespace SocialNetwork.Controllers.Api;

/// <summary>
/// REST API for user profiles. Reading is open to everyone; creating, changing and
/// deleting needs a signed-in account (same rules as the MVC pages).
/// </summary>
[ApiController]
[Route("api/users")]
[Tags("Users")]
[Produces("application/json")]
public class UsersApiController : ControllerBase
{
    private readonly IUserRepository _users;

    public UsersApiController(IUserRepository users)
    {
        _users = users;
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

    /// <summary>Creates a user.</summary>
    [HttpPost]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(UserRequest request)
    {
        if (await _users.EmailTakenAsync(request.Email.Trim()))
        {
            return EmailConflict(request.Email);
        }

        var user = new User { RegisteredAt = DateTime.Now };
        request.ApplyTo(user);
        await _users.AddAsync(user);
        await _users.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = user.Id }, user.ToDto());
    }

    /// <summary>Replaces all editable fields of a user.</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(int id, UserRequest request)
    {
        var user = await _users.FindAsync(id);
        if (user == null)
        {
            return NotFoundProblem(id);
        }

        if (await _users.EmailTakenAsync(request.Email.Trim(), id))
        {
            return EmailConflict(request.Email);
        }

        request.ApplyTo(user);
        await _users.SaveChangesAsync();

        var updated = await _users.GetWithGroupsAsync(id);
        return updated!.ToDto();
    }

    /// <summary>Deletes a user together with all of the user's memberships.</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _users.FindAsync(id);
        if (user == null)
        {
            return NotFoundProblem(id);
        }

        _users.Remove(user);
        await _users.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult NotFoundProblem(int id)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found", detail: $"There is no user with id {id}.");

    private ObjectResult EmailConflict(string email)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already used",
            detail: $"A user with the email {email.Trim()} already exists.");
}
