using System.ComponentModel.DataAnnotations;
using PostalTracking.Core.Enums;

namespace PostalTracking.Core.DTOs;

public class AddShipmentEventRequest
{
    [Required(ErrorMessage = "Trạng thái là bắt buộc")]
    public ShipmentStatus Status { get; set; }

    [Required(ErrorMessage = "Vị trí hiện tại là bắt buộc")]
    public string Location { get; set; } = string.Empty;

    public string? Description { get; set; }

    public DateTime? Timestamp { get; set; }
}
