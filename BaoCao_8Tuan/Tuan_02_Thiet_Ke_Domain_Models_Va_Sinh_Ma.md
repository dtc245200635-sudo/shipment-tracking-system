# BÁO CÁO TIẾN ĐỘ TUẦN 02: THIẾT KẾ DOMAIN MODELS, ENUMS & THUẬT TOÁN SINH MÃ THEO DÕI

- **Học phần:** Phát triển Hệ thống Phân tán & Ứng dụng Hướng Dịch vụ
- **Đề tài 08:** Hệ thống theo dõi bưu gửi (Postal Tracking System)
- **Thời gian thực hiện:** Tuần 2

---

## 1. Mục tiêu tuần 2
- Thiết kế chi tiết các thực thể nghiệp vụ (Domain Entities) đại diện cho Bưu gửi (`Shipment`) và Sự kiện hành trình (`ShipmentEvent`).
- Định nghĩa Enum trạng thái vòng đời bưu gửi theo đúng yêu cầu đề bài: `Created`, `InTransit`, `AtHub`, `Delivered`, `Failed`.
- Thiết kế hợp đồng dữ liệu sự kiện (Event Contract) `ShipmentStatusChangedEvent` phục vụ việc tuần tự hóa (serialization) gửi qua RabbitMQ.
- Xây dựng hệ thống Data Transfer Objects (DTOs) phục vụ trao đổi dữ liệu qua API.
- Nghiên cứu và cài đặt thuật toán sinh mã bưu gửi tự động (Tracking Code Generator) chuẩn quốc tế, đảm bảo tính duy nhất và không bị trùng lặp.
- Viết Unit Tests kiểm tra tính ngẫu nhiên và tính duy nhất của mã sinh ra.

---

## 2. Chi tiết thiết kế Domain Models & Enums

### 2.1. Trạng thái bưu gửi (`ShipmentStatus.cs`)
File: `src/PostalTracking.Core/Enums/ShipmentStatus.cs`

```csharp
namespace PostalTracking.Core.Enums;

public enum ShipmentStatus
{
    Created = 1,    // Đã tạo thông tin bưu gửi
    InTransit = 2,  // Đang vận chuyển giữa các điểm/trung tâm
    AtHub = 3,      // Đang xử lý tại kho trung chuyển/phân loại
    Delivered = 4,  // Giao hàng thành công đến tay người nhận
    Failed = 5      // Giao hàng thất bại (khách vắng mặt, địa chỉ sai...)
}
```

### 2.2. Thực thể Bưu gửi (`Shipment.cs`)
File: `src/PostalTracking.Core/Models/Shipment.cs`

Mỗi bưu gửi lưu giữ thông tin người gửi, người nhận, số điện thoại liên lạc, địa chỉ chi tiết, vị trí hiện tại, trạng thái hiện tại và danh sách các sự kiện trong suốt hành trình:

```csharp
using PostalTracking.Core.Enums;

namespace PostalTracking.Core.Models;

public class Shipment
{
    public int Id { get; set; }
    public string TrackingCode { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderPhone { get; set; } = string.Empty;
    public string SenderAddress { get; set; } = string.Empty;
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string RecipientAddress { get; set; } = string.Empty;
    public string CurrentLocation { get; set; } = string.Empty;
    public ShipmentStatus CurrentStatus { get; set; } = ShipmentStatus.Created;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Quan hệ 1 - N: Một bưu gửi có nhiều sự kiện hành trình
    public List<ShipmentEvent> Events { get; set; } = new();
}
```

### 2.3. Thực thể Sự kiện hành trình (`ShipmentEvent.cs`)
File: `src/PostalTracking.Core/Models/ShipmentEvent.cs`

Ghi lại từng mốc trạng thái, địa điểm quét mã, thời điểm và ghi chú chi tiết:

```csharp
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

    public Shipment? Shipment { get; set; }
}
```

---

## 3. Hợp đồng sự kiện Message Broker (`ShipmentStatusChangedEvent.cs`)
File: `src/PostalTracking.Core/Events/ShipmentStatusChangedEvent.cs`

Message contract được publish lên RabbitMQ mỗi khi trạng thái bưu gửi thay đổi:

```csharp
using PostalTracking.Core.Enums;

namespace PostalTracking.Core.Events;

public class ShipmentStatusChangedEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public string TrackingCode { get; set; } = string.Empty;
    public ShipmentStatus PreviousStatus { get; set; }
    public ShipmentStatus CurrentStatus { get; set; }
    public string Location { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? Description { get; set; }
    public string RecipientName { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
}
```

---

## 4. Thuật toán sinh mã vận đơn tự động (`TrackingCodeGenerator.cs`)

### 4.1. Cấu trúc mã bưu gửi:
- **Tiền tố:** `VN` (Ký hiệu bưu chính Việt Nam)
- **Ngày tháng:** `yyMMdd` (6 chữ số theo chuẩn ISO giúp phân vùng ngày tạo)
- **Chuỗi ký tự ngẫu nhiên an toàn:** 5 ký tự ngẫu nhiên từ bảng chữ cái đã loại bỏ các ký tự dễ gây nhầm lẫn như `I`, `O`, `0`, `1`.
- Ví dụ mã sinh ra: `VN261127DEMO1`, `VN261127X8K2M`.

### 4.2. Mã nguồn triển khai:
File: `src/PostalTracking.Core/Services/TrackingCodeGenerator.cs`

```csharp
using System.Security.Cryptography;
using PostalTracking.Core.Interfaces;

namespace PostalTracking.Core.Services;

public class TrackingCodeGenerator : ITrackingCodeGenerator
{
    private const string Chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public string GenerateCode()
    {
        var timestamp = DateTime.UtcNow.ToString("yyMMdd");
        var randomPart = new char[5];
        for (int i = 0; i < randomPart.Length; i++)
        {
            randomPart[i] = Chars[RandomNumberGenerator.GetInt32(Chars.Length)];
        }
        return $"VN{timestamp}{new string(randomPart)}";
    }
}
```

---

## 5. Kiểm thử Unit Tests cho tuần 2

File kiểm thử: `tests/PostalTracking.Tests/TrackingCodeGeneratorTests.cs`
- Kiểm tra định dạng bắt đầu bằng `VN` và độ dài tối thiểu.
- Kiểm tra sinh liên tiếp 500 mã ngẫu nhiên không có sự trùng lặp (Collisions = 0).

```csharp
[Fact]
public void GenerateCode_ShouldGenerateUniqueCodes()
{
    var generator = new TrackingCodeGenerator();
    var set = new HashSet<string>();

    for (int i = 0; i < 500; i++)
    {
        var code = generator.GenerateCode();
        Assert.DoesNotContain(code, set);
        set.Add(code);
    }
}
```
**Kết quả kiểm thử:** 2/2 tests PASSED.

---

## 6. Kế hoạch Tuần 3
- Thiết kế cơ sở dữ liệu SQLite và tích hợp Entity Framework Core trong `PostalTracking.Infrastructure`.
- Viết `TrackingDbContext` với Fluent API cấu hình Unique Index và Cascade Delete.
- Xây dựng tầng dịch vụ `TrackingService` phục vụ lưu trữ và truy vấn bưu gửi.
