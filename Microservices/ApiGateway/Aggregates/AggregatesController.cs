using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Aggregates;

/// <summary>
/// API composition in the gateway: one request of the client, several parallel requests to
/// the services, one combined answer. This replaces the JOINs of the monolith (lab 5), which
/// are impossible when every service has its own database.
/// </summary>
[ApiController]
[Route("api/aggregates")]
[Tags("Aggregates (gateway)")]
[Produces("application/json")]
public class AggregatesController : ControllerBase
{
    private readonly UserViewsClient _users;
    private readonly GroupViewsClient _groups;
    private readonly MembershipViewsClient _memberships;

    public AggregatesController(UserViewsClient users, GroupViewsClient groups, MembershipViewsClient memberships)
    {
        _users = users;
        _groups = groups;
        _memberships = memberships;
    }

    /// <summary>All users with the number of their groups.</summary>
    [HttpGet("users")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IEnumerable<UserListItem>>> UsersWithCounts()
    {
        var usersTask = _users.GetAllAsync();
        var countsTask = _memberships.CountsAsync("user");
        await Task.WhenAll(usersTask, countsTask);

        return Ok(usersTask.Result.Select(u => new UserListItem(
            u.Id, u.FullName, u.Email, u.City, u.RegisteredAt, countsTask.Result.GetValueOrDefault(u.Id))));
    }

    /// <summary>A user with their groups, roles and group categories.</summary>
    [HttpGet("users/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<UserDetails>> UserWithGroups(int id)
    {
        var userTask = _users.GetAsync(id);
        var membershipsTask = _memberships.GetAsync($"userId={id}");
        await Task.WhenAll(userTask, membershipsTask);

        if (userTask.Result is not { } user)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "User not found",
                detail: $"There is no user with id {id}.");
        }

        var memberships = membershipsTask.Result;
        var groups = await _groups.GetManyAsync(memberships.Select(m => m.GroupId));
        var items = memberships
            .Where(m => groups.ContainsKey(m.GroupId))
            .Select(m => new UserGroup(m.GroupId, m.GroupName, groups[m.GroupId].Category, m.Role, m.Note, m.JoinedAt))
            .OrderBy(g => g.GroupName)
            .ToList();
        return new UserDetails(user, items);
    }

    /// <summary>All groups with the number of members.</summary>
    [HttpGet("groups")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IEnumerable<GroupListItem>>> GroupsWithCounts()
    {
        var groupsTask = _groups.GetAllAsync();
        var countsTask = _memberships.CountsAsync("group");
        await Task.WhenAll(groupsTask, countsTask);

        return Ok(groupsTask.Result.Select(g => new GroupListItem(
            g.Id, g.Name, g.Category, g.City, g.IsPrivate, countsTask.Result.GetValueOrDefault(g.Id))));
    }

    /// <summary>A group with its members, their roles and emails.</summary>
    [HttpGet("groups/{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GroupDetails>> GroupWithMembers(int id)
    {
        var groupTask = _groups.GetAsync(id);
        var membershipsTask = _memberships.GetAsync($"groupId={id}");
        await Task.WhenAll(groupTask, membershipsTask);

        if (groupTask.Result is not { } group)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, title: "Group not found",
                detail: $"There is no group with id {id}.");
        }

        var memberships = membershipsTask.Result;
        var users = await _users.GetManyAsync(memberships.Select(m => m.UserId));
        var members = memberships
            .Where(m => users.ContainsKey(m.UserId))
            .Select(m => new GroupMember(m.UserId, users[m.UserId].FullName, users[m.UserId].Email, m.Role, m.Note, m.JoinedAt))
            .OrderBy(m => m.Role == "Administrator" ? 0 : m.Role == "Moderator" ? 1 : 2)
            .ThenBy(m => m.FullName)
            .ToList();
        return new GroupDetails(group, members);
    }

    /// <summary>Checks every service's /health endpoint.</summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ServiceHealth>>> Health(
        [FromServices] IHttpClientFactory factory, [FromServices] IConfiguration configuration)
    {
        var http = factory.CreateClient("health");
        var checks = Routing.Services.Select(async s =>
        {
            var address = configuration[$"Services:{s.Name}"]!;
            var watch = Stopwatch.StartNew();
            string status;
            try
            {
                using var response = await http.GetAsync(address.TrimEnd('/') + "/health");
                status = response.IsSuccessStatusCode ? "Healthy" : $"Unhealthy ({(int)response.StatusCode})";
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                status = "Unavailable";
            }

            return new ServiceHealth(s.Name + "Service", address, status, watch.ElapsedMilliseconds);
        });
        return Ok(await Task.WhenAll(checks));
    }
}
