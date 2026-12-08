using Microsoft.AspNetCore.Mvc;
using UsersService.Models;
using UsersService.Repositories;

namespace UsersService.Controllers;

/// <summary>
/// UsersService: CRUD of user profiles. Owns users.db. Knows nothing about groups:
/// when a profile is deleted it publishes UserDeleted, and MembershipsService removes
/// that user's memberships.
/// </summary>
[ApiController]
[Route("api/users")]
[Tags("Users")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _users;

    public UsersController(IUserRepository users)
    {
        _users = users;
    }

    /// <summary>Returns user profiles: search by name or email, filter by city, or ask for several ids at once.</summary>
    /// <param name="search">Part of the first name, last name or email.</param>
    /// <param name="city">Exact city.</param>
    /// <param name="ids">Comma-separated ids, e.g. 1,2,5 (used by other services to get names in one call).</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] string? city, [FromQuery] string? ids)
    {
        var users = await _users.GetAllAsync(search, city, ParseIds(ids));
        return Ok(users.Select(u => u.ToDto()));
    }

    /// <summary>Returns one user profile.</summary>
    [HttpGet("{id:int}", Name = nameof(GetUser))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetUser(int id)
    {
        var user = await _users.FindAsync(id);
        return user == null ? UserNotFound(id) : user.ToDto();
    }

    /// <summary>Creates a user profile. The email must be unique.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Create(UserRequest request)
    {
        if (await _users.EmailTakenAsync(request.Email))
        {
            return EmailConflict(request.Email);
        }

        var user = new UserProfile { RegisteredAt = DateTime.Now };
        request.Apply(user);
        await _users.AddAsync(user);
        await _users.SaveChangesAsync();
        return CreatedAtRoute(nameof(GetUser), new { id = user.Id }, user.ToDto());
    }

    /// <summary>Replaces a user profile.</summary>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<UserDto>> Update(int id, UserRequest request)
    {
        var user = await _users.FindAsync(id);
        if (user == null)
        {
            return UserNotFound(id);
        }

        if (await _users.EmailTakenAsync(request.Email, id))
        {
            return EmailConflict(request.Email);
        }

        request.Apply(user);
        await _users.SaveChangesAsync();
        return user.ToDto();
    }

    /// <summary>
    /// Deletes a user profile. The user's memberships are removed by MembershipsService
    /// after it receives the UserDeleted event (eventual consistency).
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _users.FindAsync(id);
        if (user == null)
        {
            return UserNotFound(id);
        }

        await _users.DeleteAsync(user);
        return NoContent();
    }

    private ObjectResult UserNotFound(int id)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found",
            detail: $"There is no user with id {id}.");

    private ObjectResult EmailConflict(string email)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is taken",
            detail: $"A user with email {email.Trim().ToLowerInvariant()} already exists.");

    private static List<int>? ParseIds(string? ids)
        => string.IsNullOrWhiteSpace(ids)
            ? null
            : ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var id) ? id : 0)
                .Where(id => id > 0)
                .ToList();
}
