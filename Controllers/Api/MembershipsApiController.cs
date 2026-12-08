using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SocialNetwork.Models;
using SocialNetwork.Models.Api;
using SocialNetwork.Repositories;
using SocialNetwork.Services;

namespace SocialNetwork.Controllers.Api;

/// <summary>
/// REST API for the User–Group link: adding users to groups, changing their role
/// and removing them. A membership is identified by the pair (userId, groupId).
/// </summary>
[ApiController]
[Route("api/memberships")]
[Tags("Memberships")]
[Produces("application/json")]
public class MembershipsApiController : ControllerBase
{
    private readonly IMembershipRepository _memberships;
    private readonly IUserRepository _users;
    private readonly IGroupRepository _groups;
    private readonly ChatService _chat;

    public MembershipsApiController(
        IMembershipRepository memberships,
        IUserRepository users,
        IGroupRepository groups,
        ChatService chat)
    {
        _memberships = memberships;
        _users = users;
        _groups = groups;
        _chat = chat;
    }

    /// <summary>Returns memberships, optionally only of one user and/or one group.</summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<MembershipDto>>> GetAll([FromQuery] int? userId, [FromQuery] int? groupId)
    {
        var memberships = await _memberships.GetAllAsync(userId, groupId);
        return Ok(memberships.Select(m => m.ToDto()));
    }

    /// <summary>Returns the membership of one user in one group.</summary>
    [HttpGet("{userId:int}/{groupId:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembershipDto>> Get(int userId, int groupId)
    {
        var membership = await _memberships.GetAsync(userId, groupId);
        return membership == null ? NotFoundProblem(userId, groupId) : membership.ToDto();
    }

    /// <summary>Adds a user to a group.</summary>
    [HttpPost]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MembershipDto>> Create(MembershipCreateRequest request)
    {
        var userId = request.UserId!.Value;
        var groupId = request.GroupId!.Value;

        if (!await _users.ExistsAsync(userId))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found",
                detail: $"There is no user with id {userId}.");
        }

        if (!await _groups.ExistsAsync(groupId))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Group not found",
                detail: $"There is no group with id {groupId}.");
        }

        if (await _memberships.ExistsAsync(userId, groupId))
        {
            return Problem(statusCode: StatusCodes.Status409Conflict, title: "Already a member",
                detail: $"User {userId} is already a member of group {groupId}.");
        }

        await _memberships.AddAsync(new Membership
        {
            UserId = userId,
            GroupId = groupId,
            Role = request.Role,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            JoinedAt = DateTime.Now
        });
        await _memberships.SaveChangesAsync();

        var created = await _memberships.GetAsync(userId, groupId);
        return CreatedAtAction(nameof(Get), new { userId, groupId }, created!.ToDto());
    }

    /// <summary>Changes the role and note of a membership.</summary>
    [HttpPut("{userId:int}/{groupId:int}")]
    [Authorize]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MembershipDto>> Update(int userId, int groupId, MembershipUpdateRequest request)
    {
        var membership = await _memberships.GetAsync(userId, groupId);
        if (membership == null)
        {
            return NotFoundProblem(userId, groupId);
        }

        membership.Role = request.Role;
        membership.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        await _memberships.SaveChangesAsync();
        return membership.ToDto();
    }

    /// <summary>Removes a user from a group (an open group chat is closed for that user at once).</summary>
    [HttpDelete("{userId:int}/{groupId:int}")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int userId, int groupId)
    {
        var membership = await _memberships.FindAsync(userId, groupId);
        if (membership == null)
        {
            return NotFoundProblem(userId, groupId);
        }

        _memberships.Remove(membership);
        await _memberships.SaveChangesAsync();
        await _chat.RevokeAccessAsync(groupId, userId);
        return NoContent();
    }

    private ObjectResult NotFoundProblem(int userId, int groupId)
        => Problem(statusCode: StatusCodes.Status404NotFound, title: "Membership not found",
            detail: $"User {userId} is not a member of group {groupId}.");
}
