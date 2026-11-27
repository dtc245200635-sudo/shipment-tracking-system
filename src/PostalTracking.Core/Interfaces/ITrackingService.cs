using PostalTracking.Core.DTOs;

namespace PostalTracking.Core.Interfaces;

public interface ITrackingService
{
    Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentResponse?> GetShipmentByCodeAsync(string trackingCode, CancellationToken cancellationToken = default);
    Task<ShipmentResponse?> AddEventAsync(string trackingCode, AddShipmentEventRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentHistoryResponse?> GetHistoryAsync(string trackingCode, CancellationToken cancellationToken = default);
    Task<List<ShipmentResponse>> GetAllShipmentsAsync(int limit = 50, CancellationToken cancellationToken = default);
}
