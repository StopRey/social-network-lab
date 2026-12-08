using BuildingBlocks.Clients;
using MembershipsService.Models;
using MembershipsService.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace MembershipsService.Controllers;

/// <summary>
/// MembershipsService: the many-to-many User–Group link. Owns memberships.db.
/// Before adding a membership it asks UsersService and GroupsService whether the user
/// and the group exist; names in responses are also taken from those services.
/// </summary>
[ApiController]
[Route("api/memberships")]
[Tags("Memberships")]
[Produces("application/json")]
public class MembershipsController : ControllerBase
{
    private readonly IMembershipRepository _memberships;
    private readonly UsersClient _users;
    private readonly GroupsClient _groups;

    public MembershipsController(IMembershipRepository memberships, UsersClient users, GroupsClient groups)
    {
        _memberships = memberships;
        _users = users;
        _groups = groups;
    }

    /// <summary>Returns memberships, optionally only of one user and/or one group.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IEnumerable<MembershipDto>>> GetAll([FromQuery] int? userId, [FromQuery] int? groupId)
    {
        var memberships = await _memberships.GetAllAsync(userId, groupId);
        return Ok(await ComposeAsync(memberships));
    }

    /// <summary>Returns how many memberships each user (by=user) or each group (by=group) has.</summary>
    [HttpGet("counts")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MembershipCount>>> Counts([FromQuery] string by = "group")
        => Ok(await _memberships.CountAsync(byGroup: !string.Equals(by, "user", StringComparison.OrdinalIgnoreCase)));

    /// <summary>Returns the membership of one user in one group.</summary>
    [HttpGet("{userId:int}/{groupId:int}", Name = nameof(GetMembership))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembershipDto>> GetMembership(int userId, int groupId)
    {
        var membership = await _memberships.GetAsync(userId, groupId);
        return membership == null ? MembershipNotFound(userId, groupId) : (await ComposeAsync([membership]))[0];
    }

    /// <summary>Adds a user to a group. The user and the group are checked in their services.</summary>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<MembershipDto>> Create(MembershipCreateRequest request)
    {
        var userId = request.UserId!.Value;
        var groupId = request.GroupId!.Value;

        if (await _memberships.GetAsync(userId, groupId) != null)
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Already a member",
                detail: $"User {userId} is already a member of group {groupId}.");
        }

        // Synchronous calls to the services that own users and groups.
        var user = await _users.GetAsync(userId);
        if (user == null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found",
                detail: $"There is no user with id {userId} (checked in UsersService).");
        }

        var group = await _groups.GetAsync(groupId);
        if (group == null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Group not found",
                detail: $"There is no group with id {groupId} (checked in GroupsService).");
        }

        var membership = new Membership
        {
            UserId = userId,
            GroupId = groupId,
            Role = request.Role,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            JoinedAt = DateTime.Now
        };
        await _memberships.AddAsync(membership);
        await _memberships.SaveChangesAsync();

        var dto = new MembershipDto(userId, user.FullName, groupId, group.Name, membership.Role, membership.Note, membership.JoinedAt);
        return CreatedAtRoute(nameof(GetMembership), new { userId, groupId }, dto);
    }

    /// <summary>Changes the role and note. The last Administrator of a group cannot be demoted.</summary>
    [HttpPut("{userId:int}/{groupId:int}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MembershipDto>> Update(int userId, int groupId, MembershipUpdateRequest request)
    {
        var membership = await _memberships.GetAsync(userId, groupId);
        if (membership == null)
        {
            return MembershipNotFound(userId, groupId);
        }

        if (request.Role != GroupRoles.Administrator && await _memberships.IsLastAdministratorAsync(membership))
        {
            return LastAdministrator(groupId);
        }

        membership.Role = request.Role;
        membership.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await _memberships.SaveChangesAsync();
        return (await ComposeAsync([membership]))[0];
    }

    /// <summary>Removes a user from a group. The last Administrator of a group cannot be removed.</summary>
    [HttpDelete("{userId:int}/{groupId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int userId, int groupId)
    {
        var membership = await _memberships.GetAsync(userId, groupId);
        if (membership == null)
        {
            return MembershipNotFound(userId, groupId);
        }

        if (await _memberships.IsLastAdministratorAsync(membership))
        {
            return LastAdministrator(groupId);
        }

        _memberships.Remove(membership);
        await _memberships.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>API composition: two batch calls give the names of all users and groups in the list.</summary>
    private async Task<List<MembershipDto>> ComposeAsync(IReadOnlyCollection<Membership> memberships)
    {
        var usersTask = _users.GetManyAsync(memberships.Select(m => m.UserId));
        var groupsTask = _groups.GetManyAsync(memberships.Select(m => m.GroupId));
        await Task.WhenAll(usersTask, groupsTask);
        var users = usersTask.Result;
        var groups = groupsTask.Result;

        return memberships.Select(m => new MembershipDto(
                m.UserId,
                users.TryGetValue(m.UserId, out var u) ? u.FullName : "(deleted user)",
                m.GroupId,
                groups.TryGetValue(m.GroupId, out var g) ? g.Name : "(deleted group)",
                m.Role,
                m.Note,
                m.JoinedAt))
            .ToList();
    }

    private ObjectResult MembershipNotFound(int userId, int groupId)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Membership not found",
            detail: $"User {userId} is not a member of group {groupId}.");

    private ObjectResult LastAdministrator(int groupId)
        => Problem(statusCode: StatusCodes.Status409Conflict, title: "Last administrator",
            detail: $"This is the only Administrator of group {groupId}: appoint another one first.");
}
