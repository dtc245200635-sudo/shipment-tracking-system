using PostalTracking.Core.Enums;

namespace PostalTracking.Core.DTOs;

public class ShipmentHistoryResponse
{
    public string TrackingCode { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public ShipmentStatus CurrentStatus { get; set; }
    public string CurrentStatusText => CurrentStatus.ToString();
    public string CurrentLocation { get; set; } = string.Empty;
    public List<ShipmentEventResponse> Events { get; set; } = new();
}
