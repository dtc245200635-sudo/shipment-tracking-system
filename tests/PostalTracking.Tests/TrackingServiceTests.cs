using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PostalTracking.Core.DTOs;
using PostalTracking.Core.Enums;
using PostalTracking.Core.Interfaces;
using PostalTracking.Core.Services;
using PostalTracking.Infrastructure.Data;
using PostalTracking.Infrastructure.Messaging;
using PostalTracking.Infrastructure.Services;
using Xunit;

namespace PostalTracking.Tests;

public class TrackingServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TrackingDbContext _dbContext;
    private readonly TrackingService _service;
    private readonly InMemoryPublisherMock _mockPublisher;
    private readonly InMemoryEventChannel _eventChannel;

    public TrackingServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<TrackingDbContext>()
            .UseSqlite(_connection)
            .Options;

        _dbContext = new TrackingDbContext(options);
        _dbContext.Database.EnsureCreated();

        _mockPublisher = new InMemoryPublisherMock();
        _eventChannel = new InMemoryEventChannel();

        _service = new TrackingService(
            _dbContext,
            new TrackingCodeGenerator(),
            _mockPublisher,
            _eventChannel,
            NullLogger<TrackingService>.Instance);
    }

    [Fact]
    public async Task CreateShipment_ShouldCreateShipmentAndInitialEvent()
    {
        // Arrange
        var request = new CreateShipmentRequest
        {
            SenderName = "Nguyễn Văn A",
            SenderPhone = "0901234567",
            SenderAddress = "Hà Nội",
            RecipientName = "Trần Thị B",
            RecipientPhone = "0987654321",
            RecipientAddress = "TP. Hồ Chí Minh",
            InitialLocation = "Bưu cục Cầu Giấy, Hà Nội",
            Description = "Kiện hàng tài liệu hợp đồng"
        };

        // Act
        var result = await _service.CreateShipmentAsync(request);

        // Assert
        Assert.NotNull(result);
        Assert.StartsWith("VN", result.TrackingCode);
        Assert.Equal(ShipmentStatus.Created, result.CurrentStatus);
        Assert.Equal("Bưu cục Cầu Giấy, Hà Nội", result.CurrentLocation);
        Assert.Single(result.Events!);
        Assert.Equal(ShipmentStatus.Created, result.Events![0].Status);

        // Verify published event
        Assert.Single(_mockPublisher.PublishedEvents);
    }

    [Fact]
    public async Task AddEvent_ShouldUpdateStatusAndAppendHistory()
    {
        // Arrange
        var createRequest = new CreateShipmentRequest
        {
            SenderName = "Lê Văn C",
            RecipientName = "Phạm Thị D",
            RecipientPhone = "0911222333",
            InitialLocation = "Hà Nội"
        };
        var created = await _service.CreateShipmentAsync(createRequest);

        // Act 1: Transition to InTransit
        var transitRequest = new AddShipmentEventRequest
        {
            Status = ShipmentStatus.InTransit,
            Location = "Đang trên đường đến Đà Nẵng",
            Description = "Rời bưu cục Hà Nội"
        };
        var updated1 = await _service.AddEventAsync(created.TrackingCode, transitRequest);

        // Act 2: Transition to AtHub
        var hubRequest = new AddShipmentEventRequest
        {
            Status = ShipmentStatus.AtHub,
            Location = "Kho trung chuyển Đà Nẵng",
            Description = "Nhập kho trung chuyển"
        };
        var updated2 = await _service.AddEventAsync(created.TrackingCode, hubRequest);

        // Act 3: Transition to Delivered
        var deliveredRequest = new AddShipmentEventRequest
        {
            Status = ShipmentStatus.Delivered,
            Location = "Đà Nẵng",
            Description = "Khách hàng đã nhận hàng"
        };
        var updated3 = await _service.AddEventAsync(created.TrackingCode, deliveredRequest);

        // Assert
        Assert.NotNull(updated3);
        Assert.Equal(ShipmentStatus.Delivered, updated3.CurrentStatus);
        Assert.Equal("Đà Nẵng", updated3.CurrentLocation);
        Assert.Equal(4, updated3.Events!.Count); // Created + InTransit + AtHub + Delivered

        // Verify history lookup
        var history = await _service.GetHistoryAsync(created.TrackingCode);
        Assert.NotNull(history);
        Assert.Equal(4, history.Events.Count);
        Assert.Equal(ShipmentStatus.Created, history.Events[0].Status);
        Assert.Equal(ShipmentStatus.InTransit, history.Events[1].Status);
        Assert.Equal(ShipmentStatus.AtHub, history.Events[2].Status);
        Assert.Equal(ShipmentStatus.Delivered, history.Events[3].Status);
    }

    [Fact]
    public async Task AddEvent_WithNonExistentCode_ShouldReturnNull()
    {
        // Act
        var result = await _service.AddEventAsync("VN999999NOTFOUND", new AddShipmentEventRequest
        {
            Status = ShipmentStatus.InTransit,
            Location = "Kho"
        });

        // Assert
        Assert.Null(result);
    }

    public void Dispose()
    {
        _dbContext.Dispose();
        _connection.Dispose();
    }
}

public class InMemoryPublisherMock : IMessagePublisher
{
    public List<object> PublishedEvents { get; } = new();

    public Task PublishAsync<T>(string queueOrTopic, T message, CancellationToken cancellationToken = default) where T : class
    {
        PublishedEvents.Add(message);
        return Task.CompletedTask;
    }
}
