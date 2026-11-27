using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using PostalTracking.Core.DTOs;
using PostalTracking.Core.Enums;
using PostalTracking.Core.Events;
using PostalTracking.Core.Interfaces;
using PostalTracking.Core.Models;
using PostalTracking.Infrastructure.Data;
using PostalTracking.Infrastructure.Messaging;

namespace PostalTracking.Infrastructure.Services;

public class TrackingService : ITrackingService
{
    private readonly TrackingDbContext _dbContext;
    private readonly ITrackingCodeGenerator _codeGenerator;
    private readonly IMessagePublisher _messagePublisher;
    private readonly InMemoryEventChannel _eventChannel;
    private readonly ILogger<TrackingService> _logger;

    public TrackingService(
        TrackingDbContext dbContext,
        ITrackingCodeGenerator codeGenerator,
        IMessagePublisher messagePublisher,
        InMemoryEventChannel eventChannel,
        ILogger<TrackingService> logger)
    {
        _dbContext = dbContext;
        _codeGenerator = codeGenerator;
        _messagePublisher = messagePublisher;
        _eventChannel = eventChannel;
        _logger = logger;
    }

    public async Task<ShipmentResponse> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default)
    {
        string trackingCode;
        // Ensure uniqueness
        do
        {
            trackingCode = _codeGenerator.GenerateCode();
        } while (await _dbContext.Shipments.AnyAsync(s => s.TrackingCode == trackingCode, cancellationToken));

        var now = DateTime.UtcNow;
        var shipment = new Shipment
        {
            TrackingCode = trackingCode,
            SenderName = request.SenderName.Trim(),
            SenderPhone = request.SenderPhone.Trim(),
            SenderAddress = request.SenderAddress.Trim(),
            RecipientName = request.RecipientName.Trim(),
            RecipientPhone = request.RecipientPhone.Trim(),
            RecipientAddress = request.RecipientAddress.Trim(),
            CurrentLocation = request.InitialLocation.Trim(),
            CurrentStatus = ShipmentStatus.Created,
            CreatedAt = now,
            UpdatedAt = now
        };

        var initialEvent = new ShipmentEvent
        {
            TrackingCode = trackingCode,
            Status = ShipmentStatus.Created,
            Location = request.InitialLocation.Trim(),
            Timestamp = now,
            Description = request.Description ?? "Đã tạo thông tin bưu gửi thành công trên hệ thống."
        };

        shipment.Events.Add(initialEvent);

        _dbContext.Shipments.Add(shipment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created shipment {TrackingCode} with initial status {Status} at {Location}",
            trackingCode, shipment.CurrentStatus, shipment.CurrentLocation);

        // Publish Event
        var statusEvent = new ShipmentStatusChangedEvent
        {
            TrackingCode = trackingCode,
            PreviousStatus = ShipmentStatus.Created,
            CurrentStatus = ShipmentStatus.Created,
            Location = shipment.CurrentLocation,
            Timestamp = now,
            Description = initialEvent.Description,
            RecipientName = shipment.RecipientName,
            RecipientPhone = shipment.RecipientPhone,
            SenderName = shipment.SenderName
        };

        await _messagePublisher.PublishAsync("shipment.status.changed", statusEvent, cancellationToken);
        await _eventChannel.PublishAsync(statusEvent, cancellationToken);

        return MapToShipmentResponse(shipment);
    }

    public async Task<ShipmentResponse?> GetShipmentByCodeAsync(string trackingCode, CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.Events.OrderBy(e => e.Timestamp))
            .FirstOrDefaultAsync(s => s.TrackingCode.ToUpper() == trackingCode.ToUpper(), cancellationToken);

        return shipment == null ? null : MapToShipmentResponse(shipment);
    }

    public async Task<ShipmentResponse?> AddEventAsync(string trackingCode, AddShipmentEventRequest request, CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.Events)
            .FirstOrDefaultAsync(s => s.TrackingCode.ToUpper() == trackingCode.ToUpper(), cancellationToken);

        if (shipment == null)
        {
            return null;
        }

        var prevStatus = shipment.CurrentStatus;
        var now = request.Timestamp ?? DateTime.UtcNow;

        shipment.CurrentStatus = request.Status;
        shipment.CurrentLocation = request.Location.Trim();
        shipment.UpdatedAt = now;

        var shipmentEvent = new ShipmentEvent
        {
            ShipmentId = shipment.Id,
            TrackingCode = shipment.TrackingCode,
            Status = request.Status,
            Location = request.Location.Trim(),
            Timestamp = now,
            Description = request.Description ?? $"Cập nhật trạng thái thành {request.Status} tại {request.Location.Trim()}"
        };

        shipment.Events.Add(shipmentEvent);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Updated shipment {TrackingCode}: {Prev} -> {Current} at {Location}",
            shipment.TrackingCode, prevStatus, shipment.CurrentStatus, shipment.CurrentLocation);

        // Publish event to RabbitMQ & internal channel
        var statusEvent = new ShipmentStatusChangedEvent
        {
            TrackingCode = shipment.TrackingCode,
            PreviousStatus = prevStatus,
            CurrentStatus = shipment.CurrentStatus,
            Location = shipment.CurrentLocation,
            Timestamp = now,
            Description = shipmentEvent.Description,
            RecipientName = shipment.RecipientName,
            RecipientPhone = shipment.RecipientPhone,
            SenderName = shipment.SenderName
        };

        await _messagePublisher.PublishAsync("shipment.status.changed", statusEvent, cancellationToken);
        await _eventChannel.PublishAsync(statusEvent, cancellationToken);

        return MapToShipmentResponse(shipment);
    }

    public async Task<ShipmentHistoryResponse?> GetHistoryAsync(string trackingCode, CancellationToken cancellationToken = default)
    {
        var shipment = await _dbContext.Shipments
            .Include(s => s.Events)
            .FirstOrDefaultAsync(s => s.TrackingCode.ToUpper() == trackingCode.ToUpper(), cancellationToken);

        if (shipment == null)
        {
            return null;
        }

        return new ShipmentHistoryResponse
        {
            TrackingCode = shipment.TrackingCode,
            SenderName = shipment.SenderName,
            RecipientName = shipment.RecipientName,
            CurrentStatus = shipment.CurrentStatus,
            CurrentLocation = shipment.CurrentLocation,
            Events = shipment.Events
                .OrderBy(e => e.Timestamp)
                .Select(e => new ShipmentEventResponse
                {
                    Id = e.Id,
                    TrackingCode = e.TrackingCode,
                    Status = e.Status,
                    Location = e.Location,
                    Timestamp = e.Timestamp,
                    Description = e.Description
                })
                .ToList()
        };
    }

    public async Task<List<ShipmentResponse>> GetAllShipmentsAsync(int limit = 50, CancellationToken cancellationToken = default)
    {
        var list = await _dbContext.Shipments
            .Include(s => s.Events)
            .OrderByDescending(s => s.UpdatedAt)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return list.Select(MapToShipmentResponse).ToList();
    }

    private static ShipmentResponse MapToShipmentResponse(Shipment s)
    {
        return new ShipmentResponse
        {
            TrackingCode = s.TrackingCode,
            SenderName = s.SenderName,
            SenderPhone = s.SenderPhone,
            SenderAddress = s.SenderAddress,
            RecipientName = s.RecipientName,
            RecipientPhone = s.RecipientPhone,
            RecipientAddress = s.RecipientAddress,
            CurrentLocation = s.CurrentLocation,
            CurrentStatus = s.CurrentStatus,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt,
            Events = s.Events?
                .OrderBy(e => e.Timestamp)
                .Select(e => new ShipmentEventResponse
                {
                    Id = e.Id,
                    TrackingCode = e.TrackingCode,
                    Status = e.Status,
                    Location = e.Location,
                    Timestamp = e.Timestamp,
                    Description = e.Description
                })
                .ToList()
        };
    }
}
