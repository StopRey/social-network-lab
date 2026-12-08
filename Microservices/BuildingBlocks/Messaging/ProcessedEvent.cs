namespace BuildingBlocks.Messaging;

/// <summary>
/// Inbox record of a received event. Delivery is at-least-once, so the receiver stores
/// the ids it has handled and ignores repeats (idempotent consumer).
/// </summary>
public class ProcessedEvent
{
    public Guid Id { get; set; }

    public string Type { get; set; } = string.Empty;

    public DateTime ProcessedAt { get; set; } = DateTime.UtcNow;
}
