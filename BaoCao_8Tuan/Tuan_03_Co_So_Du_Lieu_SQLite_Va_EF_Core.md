# BÁO CÁO TIẾN ĐỘ TUẦN 03: THIẾT KẾ CƠ SỞ DỮ LIỆU SQLITE & ENTITY FRAMEWORK CORE

- **Học phần:** Phát triển Hệ thống Phân tán & Ứng dụng Hướng Dịch vụ
- **Đề tài 08:** Hệ thống theo dõi bưu gửi (Postal Tracking System)
- **Thời gian thực hiện:** Tuần 3

---

## 1. Mục tiêu tuần 3
- Lựa chọn giải pháp lưu trữ dữ liệu bền vững (Persistence Layer) đáp ứng yêu cầu độc lập, không phụ thuộc máy chủ bên ngoài: **SQLite** kết hợp **Entity Framework Core 10**.
- Cài đặt `TrackingDbContext` sử dụng Fluent API để cấu hình quan hệ ràng buộc bảng, chỉ mục duy nhất (Unique Index) và xóa liên đới (Cascade Delete).
- Hiện thực hóa tầng dịch vụ nghiệp vụ `TrackingService` bao gồm:
  - Khởi tạo bưu gửi kèm sự kiện ban đầu (`CreateShipmentAsync`).
  - Cập nhật trạng thái và vị trí tại từng điểm xử lý (`AddEventAsync`).
  - Truy vấn trạng thái hiện tại theo mã theo dõi (`GetShipmentByCodeAsync`).
  - Truy vấn toàn bộ lịch sử hành trình theo thứ tự thời gian (`GetHistoryAsync`).
- Xây dựng cơ chế tự động tạo cơ sở dữ liệu (`Database.EnsureCreatedAsync()`) và nạp dữ liệu mẫu ban đầu (Seed Data).
- Viết Unit Tests trên In-Memory SQLite Database.

---

## 2. Thiết kế Cơ sở dữ liệu với Entity Framework Core

### 2.1. Cấu trúc lược đồ dữ liệu (Database Schema)

Hệ thống gồm 2 bảng quan hệ chặt chẽ:
1. **Bảng `Shipments` (Bưu gửi):**
   - `Id` (INTEGER, Primary Key, Auto Increment)
   - `TrackingCode` (TEXT, MaxLength 32, Unique Index)
   - `SenderName` (TEXT, MaxLength 150, Not Null)
   - `SenderPhone`, `SenderAddress` (TEXT)
   - `RecipientName` (TEXT, MaxLength 150, Not Null)
   - `RecipientPhone` (TEXT, MaxLength 50, Not Null)
   - `RecipientAddress` (TEXT)
   - `CurrentLocation` (TEXT, MaxLength 200, Not Null)
   - `CurrentStatus` (INTEGER, Not Null)
   - `CreatedAt`, `UpdatedAt` (DATETIME, Not Null)
2. **Bảng `ShipmentEvents` (Lịch sử sự kiện):**
   - `Id` (INTEGER, Primary Key, Auto Increment)
   - `ShipmentId` (INTEGER, Foreign Key $\rightarrow$ `Shipments.Id`, ON DELETE CASCADE)
   - `TrackingCode` (TEXT, MaxLength 32, Index)
   - `Status` (INTEGER, Not Null)
   - `Location` (TEXT, MaxLength 200, Not Null)
   - `Timestamp` (DATETIME, Not Null)
   - `Description` (TEXT, MaxLength 500)

### 2.2. Mã nguồn `TrackingDbContext.cs`
File: `src/PostalTracking.Infrastructure/Data/TrackingDbContext.cs`

```csharp
using Microsoft.EntityFrameworkCore;
using PostalTracking.Core.Models;

namespace PostalTracking.Infrastructure.Data;

public class TrackingDbContext : DbContext
{
    public TrackingDbContext(DbContextOptions<TrackingDbContext> options) : base(options)
    {
    }

    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Shipment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TrackingCode).IsUnique();
            entity.Property(e => e.TrackingCode).HasMaxLength(32).IsRequired();
            entity.Property(e => e.SenderName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.RecipientName).HasMaxLength(150).IsRequired();
            entity.Property(e => e.RecipientPhone).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CurrentLocation).HasMaxLength(200).IsRequired();

            entity.HasMany(e => e.Events)
                  .WithOne(e => e.Shipment)
                  .HasForeignKey(e => e.ShipmentId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShipmentEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TrackingCode);
            entity.Property(e => e.TrackingCode).HasMaxLength(32).IsRequired();
            entity.Property(e => e.Location).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(500);
        });
    }
}
```

---

## 3. Tầng Dịch vụ nghiệp vụ `TrackingService.cs`

File: `src/PostalTracking.Infrastructure/Services/TrackingService.cs`

Dịch vụ đảm bảo tính toàn vẹn dữ liệu:
- Khi tạo mới một bưu gửi: tự động sinh mã `TrackingCode`, thêm sự kiện mốc `Created` đầu tiên, lưu DB và đồng thời kích hoạt phát sự kiện `ShipmentStatusChangedEvent`.
- Khi cập nhật sự kiện: tìm kiếm bưu gửi theo mã, ghi nhận trạng thái cũ (`PreviousStatus`), cập nhật trạng thái mới (`CurrentStatus`), cập nhật vị trí hiện tại và thời gian `UpdatedAt`, lưu sự kiện mới vào bảng `ShipmentEvents`.

```csharp
public async Task<ShipmentResponse?> AddEventAsync(string trackingCode, AddShipmentEventRequest request, CancellationToken cancellationToken = default)
{
    var shipment = await _dbContext.Shipments
        .Include(s => s.Events)
        .FirstOrDefaultAsync(s => s.TrackingCode.ToUpper() == trackingCode.ToUpper(), cancellationToken);

    if (shipment == null) return null;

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

    // Phát sự kiện sang Message Broker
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
```

---

## 4. Tự động Khởi tạo & Dữ liệu mẫu (Seed Data)

Khi ứng dụng `PostalTracking.Api` khởi động, hệ thống tự động kiểm tra và khởi tạo file CSDL `postal_tracking.db`:
- Tạo bưu gửi mẫu `VN261127DEMO1` từ Hà Nội đi TP. Hồ Chí Minh.
- Giúp người dùng có thể tra cứu và trải nghiệm ngay trên giao diện mà không cần phải nhập liệu thủ công từ đầu.

---

## 5. Kết quả kiểm thử Tuần 3
- CSDL SQLite hoạt động ổn định, file `postal_tracking.db` lưu trữ đầy đủ bảng và ràng buộc khóa ngoại.
- Thực hiện kiểm thử Unit Test `TrackingServiceTests` trên In-Memory SQLite:
  - `CreateShipment_ShouldCreateShipmentAndInitialEvent`: PASS
  - `AddEvent_ShouldUpdateStatusAndAppendHistory`: PASS
  - `AddEvent_WithNonExistentCode_ShouldReturnNull`: PASS

---

## 6. Kế hoạch Tuần 4
- Tích hợp Message Broker **RabbitMQ** để gửi tin nhắn bất đồng bộ khi bưu gửi thay đổi trạng thái.
- Xây dựng `RabbitMQMessagePublisher` và cơ chế chống lỗi gián đoạn kết nối (Resilience Fallback).
- Viết file `docker-compose.yml` để chạy RabbitMQ cục bộ.
