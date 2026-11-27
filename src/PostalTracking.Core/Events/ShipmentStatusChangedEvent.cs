using PostalTracking.Core.Enums;

namespace PostalTracking.Core.Events;

public class ShipmentStatusChangedEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public string TrackingCode { get; set; } = string.Empty;
    public ShipmentStatus PreviousStatus { get; set; }
    public ShipmentStatus CurrentStatus { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
}
