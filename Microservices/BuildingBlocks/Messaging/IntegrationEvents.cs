namespace BuildingBlocks.Messaging;

/// <summary>
/// Events that services publish to each other. They travel inside an
/// <see cref="EventEnvelope"/>; the receiver picks the handler by <see cref="EventEnvelope.Type"/>.
/// </summary>
public static class EventTypes
{
    public const string UserDeleted = "UserDeleted";
    public const string GroupCreated = "GroupCreated";
    public const string GroupDeleted = "GroupDeleted";
}

/// <summary>A user profile was deleted in UsersService: their memberships must go.</summary>
public record UserDeleted(int UserId);

/// <summary>A group was created in GroupsService: its founder becomes the group Administrator.</summary>
public record GroupCreated(int GroupId, int FounderUserId);

/// <summary>A group was deleted in GroupsService: its memberships must go.</summary>
public record GroupDeleted(int GroupId);

/// <summary>What goes over the wire: event id (for idempotency), type, time, and the event as JSON.</summary>
public record EventEnvelope(Guid Id, string Type, DateTime OccurredAt, string Source, string Payload);
