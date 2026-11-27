using System.ComponentModel.DataAnnotations;

namespace PostalTracking.Core.DTOs;

public class CreateShipmentRequest
{
    [Required(ErrorMessage = "Người gửi không được để trống")]
    public string SenderName { get; set; } = string.Empty;

    public string SenderPhone { get; set; } = string.Empty;

    public string SenderAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Người nhận không được để trống")]
    public string RecipientName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại người nhận không được để trống")]
    public string RecipientPhone { get; set; } = string.Empty;

    public string RecipientAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vị trí khởi tạo không được để trống")]
    public string InitialLocation { get; set; } = string.Empty;

    public string? Description { get; set; }
}
