using PostalTracking.Core.Enums;

namespace PostalTracking.Core.DTOs;

public class ShipmentEventResponse
{
    public int Id { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public ShipmentStatus Status { get; set; }
    public string StatusText => Status.ToString();
    public string Location { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
    public string? Description { get; set; }
}
