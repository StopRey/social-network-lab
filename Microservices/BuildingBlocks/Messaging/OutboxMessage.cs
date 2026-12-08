using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace BuildingBlocks.Messaging;

/// <summary>
/// Transactional outbox: an event is stored in the service's own database in the same
/// SaveChanges as the data change, so it is never lost and never sent for a change that
/// was rolled back. <see cref="OutboxDispatcher{TContext}"/> delivers it afterwards.
/// </summary>
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Type { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public DateTime OccurredAt { get; set; } = DateTime.UtcNow;

    public DateTime? ProcessedAt { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }

    public static OutboxMessage From<TEvent>(string type, TEvent @event) => new()
    {
        Type = type,
        Payload = JsonSerializer.Serialize(@event, JsonSerializerOptions.Web)
    };
}

/// <summary>A database context that has an outbox table.</summary>
public interface IOutboxContext
{
    DbSet<OutboxMessage> OutboxMessages { get; }
}
