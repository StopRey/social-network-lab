using BuildingBlocks.Clients;
using GroupsService.Models;
using GroupsService.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace GroupsService.Controllers;

/// <summary>
/// GroupsService: CRUD of groups. Owns groups.db. Asks UsersService whether the founder
/// exists (synchronous HTTP call) and tells MembershipsService about new and deleted
/// groups with events (GroupCreated, GroupDeleted).
/// </summary>
[ApiController]
[Route("api/groups")]
[Tags("Groups")]
[Produces("application/json")]
public class GroupsController : ControllerBase
{
    private readonly IGroupRepository _groups;
    private readonly UsersClient _users;

    public GroupsController(IGroupRepository groups, UsersClient users)
    {
        _groups = groups;
        _users = users;
    }

    /// <summary>Returns groups: search by name or description, filter by category, or ask for several ids at once.</summary>
    /// <param name="search">Part of the name or description.</param>
    /// <param name="category">IT, Education, Hobby, Sport, Music or Travel.</param>
    /// <param name="ids">Comma-separated ids, e.g. 1,3.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GroupDto>>> GetAll(
        [FromQuery] string? search, [FromQuery] string? category, [FromQuery] string? ids)
    {
        var groups = await _groups.GetAllAsync(search, category, ParseIds(ids));
        return Ok(groups.Select(g => g.ToDto()));
    }

    /// <summary>Returns one group.</summary>
    [HttpGet("{id:int}", Name = nameof(GetGroup))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> GetGroup(int id)
    {
        var group = await _groups.FindAsync(id);
        return group == null ? GroupNotFound(id) : group.ToDto();
    }

    /// <summary>
    /// Creates a group. The founder must exist in UsersService; MembershipsService then makes
    /// them the group Administrator (GroupCreated event).
    /// </summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GroupDto>> Create(GroupCreateRequest request)
    {
        var founderId = request.FounderUserId!.Value;
        if (await _users.GetAsync(founderId) == null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found",
                detail: $"There is no user with id {founderId} (checked in UsersService).");
        }

        var group = new Group { CreatedAt = DateTime.Now };
        request.Apply(group);
        await _groups.CreateAsync(group, founderId);
        return CreatedAtRoute(nameof(GetGroup), new { id = group.Id }, group.ToDto());
    }

    /// <summary>Replaces a group.</summary>
    [HttpPut("{id:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> Update(int id, GroupRequest request)
    {
        var group = await _groups.FindAsync(id);
        if (group == null)
        {
            return GroupNotFound(id);
        }

        request.Apply(group);
        await _groups.SaveChangesAsync();
        return group.ToDto();
    }

    /// <summary>Deletes a group. Its memberships are removed by MembershipsService (GroupDeleted event).</summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var group = await _groups.FindAsync(id);
        if (group == null)
        {
            return GroupNotFound(id);
        }

        await _groups.DeleteAsync(group);
        return NoContent();
    }

    private ObjectResult GroupNotFound(int id)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Group not found",
            detail: $"There is no group with id {id}.");

    private static List<int>? ParseIds(string? ids)
        => string.IsNullOrWhiteSpace(ids)
            ? null
            : ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var id) ? id : 0)
                .Where(id => id > 0)
                .ToList();
}
