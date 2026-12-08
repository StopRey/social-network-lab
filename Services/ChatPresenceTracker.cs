using System.Collections.Concurrent;

namespace SocialNetwork.Services;

/// <summary>
/// Remembers which chat page each SignalR connection has open (singleton, in memory),
/// so the chat can show who is online and drop members removed from a group.
/// </summary>
public class ChatPresenceTracker
{
    public record Presence(int GroupId, int ProfileId);

    private readonly ConcurrentDictionary<string, Presence> _connections = new();

    public void Join(string connectionId, int groupId, int profileId)
        => _connections[connectionId] = new Presence(groupId, profileId);

    public Presence? Leave(string connectionId)
        => _connections.TryRemove(connectionId, out var presence) ? presence : null;

    public int[] OnlineProfiles(int groupId)
        => _connections.Values.Where(p => p.GroupId == groupId).Select(p => p.ProfileId).Distinct().ToArray();

    public string[] ConnectionsOf(int groupId, int profileId)
        => _connections.Where(c => c.Value.GroupId == groupId && c.Value.ProfileId == profileId)
            .Select(c => c.Key)
            .ToArray();
}
