using BuildingBlocks.Clients;

namespace ApiGateway.Aggregates;

// Shapes of the services' responses as the gateway reads them.
public record UserView(int Id, string FirstName, string LastName, string FullName, string Email,
    DateOnly BirthDate, string City, string? Bio, DateTime RegisteredAt);

public record GroupView(int Id, string Name, string Description, string Category, string City, bool IsPrivate, DateTime CreatedAt);

public record MembershipView(int UserId, string UserName, int GroupId, string GroupName, string Role, string? Note, DateTime JoinedAt);

public record MembershipCount(int Id, int Count);

// What the aggregate endpoints return: data of several services in one response.

/// <summary>A user with the number of groups (UsersService + MembershipsService).</summary>
public record UserListItem(int Id, string FullName, string Email, string City, DateTime RegisteredAt, int GroupCount);

/// <summary>A user with their groups (UsersService + MembershipsService + GroupsService).</summary>
public record UserDetails(UserView User, IReadOnlyList<UserGroup> Groups);

public record UserGroup(int GroupId, string GroupName, string Category, string Role, string? Note, DateTime JoinedAt);

/// <summary>A group with the number of members (GroupsService + MembershipsService).</summary>
public record GroupListItem(int Id, string Name, string Category, string City, bool IsPrivate, int MemberCount);

/// <summary>A group with its members (GroupsService + MembershipsService + UsersService).</summary>
public record GroupDetails(GroupView Group, IReadOnlyList<GroupMember> Members);

public record GroupMember(int UserId, string FullName, string Email, string Role, string? Note, DateTime JoinedAt);

/// <summary>Whether one service answers its health check.</summary>
public record ServiceHealth(string Service, string Address, string Status, long ElapsedMs);

// Typed clients of the gateway (same resilience pipeline as between services).

public class UserViewsClient(HttpClient http) : ServiceClient<UserView>(http, "UsersService", "api/users")
{
    public Task<Dictionary<int, UserView>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default)
        => GetManyAsync(ids, u => u.Id, ct);
}

public class GroupViewsClient(HttpClient http) : ServiceClient<GroupView>(http, "GroupsService", "api/groups")
{
    public Task<Dictionary<int, GroupView>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default)
        => GetManyAsync(ids, g => g.Id, ct);
}

public class MembershipViewsClient(HttpClient http)
{
    public async Task<List<MembershipView>> GetAsync(string query, CancellationToken ct = default)
    {
        try
        {
            return await http.GetFromJsonAsync<List<MembershipView>>($"api/memberships?{query}", ct) ?? [];
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException || ex.GetType().Name is "TimeoutRejectedException" or "BrokenCircuitException")
        {
            throw new DownstreamUnavailableException("MembershipsService", ex);
        }
    }

    public async Task<Dictionary<int, int>> CountsAsync(string by, CancellationToken ct = default)
    {
        try
        {
            var counts = await http.GetFromJsonAsync<List<MembershipCount>>($"api/memberships/counts?by={by}", ct) ?? [];
            return counts.ToDictionary(c => c.Id, c => c.Count);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException || ex.GetType().Name is "TimeoutRejectedException" or "BrokenCircuitException")
        {
            throw new DownstreamUnavailableException("MembershipsService", ex);
        }
    }
}
