using PostalTracking.Core.Enums;

namespace PostalTracking.Core.DTOs;

public class ShipmentResponse
{
    public string TrackingCode { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderPhone { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string CurrentLocation { get; set; } = string.Empty;
    public ShipmentStatus CurrentStatus { get; set; }
    public string CurrentStatusText => CurrentStatus.ToString();
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<ShipmentEventResponse>? Events { get; set; }
}
