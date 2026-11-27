using PostalTracking.Core.Enums;

namespace PostalTracking.Core.Models;

public class ShipmentEvent
{
    public int Id { get; set; }
    public int ShipmentId { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }

    // Navigation property
    public Shipment? Shipment { get; set; }
}
