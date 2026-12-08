using System.Text.Json;
using BuildingBlocks.Messaging;
using MembershipsService.Data;
using MembershipsService.Models;
using MembershipsService.Repositories;

namespace MembershipsService.Events;

/// <summary>
/// Applies events from UsersService and GroupsService to memberships.db.
/// Each event id is stored in the inbox, so a repeated delivery changes nothing.
/// </summary>
public class MembershipEventHandler
{
    private readonly MembershipsDbContext _db;
    private readonly IMembershipRepository _memberships;
    private readonly ILogger<MembershipEventHandler> _logger;

    public MembershipEventHandler(MembershipsDbContext db, IMembershipRepository memberships, ILogger<MembershipEventHandler> logger)
    {
        _db = db;
        _memberships = memberships;
        _logger = logger;
    }

    /// <returns>False if the event type is unknown.</returns>
    public async Task<bool> HandleAsync(EventEnvelope envelope)
    {
        if (await _db.ProcessedEvents.FindAsync(envelope.Id) != null)
        {
            _logger.LogInformation("Event {Id} ({Type}) was already handled", envelope.Id, envelope.Type);
            return true;
        }

        await using var tx = await _db.Database.BeginTransactionAsync();
        switch (envelope.Type)
        {
            case EventTypes.UserDeleted:
                var user = Read<UserDeleted>(envelope);
                var byUser = await _memberships.RemoveByUserAsync(user.UserId);
                _logger.LogInformation("UserDeleted {UserId}: {Count} memberships removed", user.UserId, byUser);
                break;

            case EventTypes.GroupDeleted:
                var deleted = Read<GroupDeleted>(envelope);
                var byGroup = await _memberships.RemoveByGroupAsync(deleted.GroupId);
                _logger.LogInformation("GroupDeleted {GroupId}: {Count} memberships removed", deleted.GroupId, byGroup);
                break;

            case EventTypes.GroupCreated:
                var created = Read<GroupCreated>(envelope);
                if (await _memberships.GetAsync(created.FounderUserId, created.GroupId) == null)
                {
                    await _memberships.AddAsync(new Membership
                    {
                        UserId = created.FounderUserId,
                        GroupId = created.GroupId,
                        Role = GroupRoles.Administrator,
                        Note = "Group founder",
                        JoinedAt = envelope.OccurredAt.ToLocalTime()
                    });
                }

                _logger.LogInformation("GroupCreated {GroupId}: user {UserId} is its Administrator", created.GroupId, created.FounderUserId);
                break;

            default:
                return false;
        }

        _db.ProcessedEvents.Add(new ProcessedEvent { Id = envelope.Id, Type = envelope.Type });
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return true;
    }

    private static T Read<T>(EventEnvelope envelope)
        => JsonSerializer.Deserialize<T>(envelope.Payload, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException($"Empty payload of {envelope.Type}.");
}
