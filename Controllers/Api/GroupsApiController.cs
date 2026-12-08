using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Models;
using SocialNetwork.Models.Api;
using SocialNetwork.Repositories;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers.Api;

/// <summary>
/// REST API for groups. Reading is open to everyone. A user with a profile creates groups
/// and becomes their Administrator; only group Administrators (or the site administrator)
/// change and delete a group.
/// </summary>
[ApiController]
[Route("api/groups")]
[Tags("Groups")]
[Produces("application/json")]
public class GroupsApiController : ControllerBase
{
    private readonly IGroupRepository _groups;
    private readonly AccessService _access;

    public GroupsApiController(IGroupRepository groups, AccessService access)
    {
        _groups = groups;
        _access = access;
    }

    /// <summary>Returns all groups, optionally filtered by text and category.</summary>
    /// <param name="search">Text to look for in the name, description or city.</param>
    /// <param name="category">IT, Education, Hobby, Sport, Music or Travel.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<GroupDto>>> GetAll([FromQuery] string? search, [FromQuery] string? category)
    {
        var groups = await _groups.GetAllAsync(search, category);
        return Ok(groups.Select(g => g.ToDto()));
    }

    /// <summary>Returns one group with its members.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDetailsDto>> Get(int id)
    {
        var group = await _groups.GetWithMembersAsync(id);
        return group == null ? NotFoundProblem(id) : group.ToDetailsDto();
    }

    /// <summary>Creates a group; the signed-in user becomes its Administrator.</summary>
    [HttpPost]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<GroupDto>> Create(GroupRequest request)
    {
        var me = await _access.CurrentAsync();
        if (!AccessService.CanCreateGroup(me))
        {
            return this.Denied("Create your profile first: groups are founded by profiles.");
        }

        var group = new Group { CreatedAt = DateTime.Now };
        request.ApplyTo(group);
        if (me.ProfileId != null)
        {
            group.Memberships.Add(new Membership
            {
                UserId = me.ProfileId.Value,
                Role = AccessService.GroupAdministrator,
                JoinedAt = group.CreatedAt,
                Note = "Group founder"
            });
        }

        await _groups.AddAsync(group);
        await _groups.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = group.Id }, group.ToDto());
    }

    /// <summary>Replaces all editable fields of a group (group Administrator or site administrator).</summary>
    [HttpPut("{id:int}")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupDto>> Update(int id, GroupRequest request)
    {
        var group = await _groups.FindAsync(id);
        if (group == null)
        {
            return NotFoundProblem(id);
        }

        if (!await _access.CanManageGroupAsync(await _access.CurrentAsync(), id))
        {
            return this.Denied("Only administrators of this group can change it.");
        }

        request.ApplyTo(group);
        await _groups.SaveChangesAsync();

        var updated = await _groups.GetWithMembersAsync(id);
        return updated!.ToDto();
    }

    /// <summary>Deletes a group together with its memberships and chat (group Administrator or site administrator).</summary>
    [HttpDelete("{id:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var group = await _groups.FindAsync(id);
        if (group == null)
        {
            return NotFoundProblem(id);
        }

        if (!await _access.CanManageGroupAsync(await _access.CurrentAsync(), id))
        {
            return this.Denied("Only administrators of this group can delete it.");
        }

        _groups.Remove(group);
        await _groups.SaveChangesAsync();
        return NoContent();
    }

    private ObjectResult NotFoundProblem(int id)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Group not found", detail: $"There is no group with id {id}.");
}
