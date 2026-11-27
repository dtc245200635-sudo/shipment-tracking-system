# Đề tài 08: Hệ thống Theo dõi Bưu gửi (Postal Tracking System)

Hệ thống quản lý và theo dõi hành trình của bưu gửi qua nhiều điểm xử lý, phát sự kiện khi trạng thái bưu gửi thay đổi và thông báo đến người dùng đang theo dõi.

---

## 1. Tiến độ thực hiện (Cập nhật đến Tuần 3)

- **Tuần 1:** Khảo sát bài toán, phân tích yêu cầu chức năng & phi chức năng, thiết kế kiến trúc phân tán hướng sự kiện (Event-Driven Architecture), khởi tạo cấu trúc Solution và các dự án thành phần.
- **Tuần 2:** Xây dựng tầng Domain Core: Thiết kế các trạng thái bưu gửi (`Created`, `InTransit`, `AtHub`, `Delivered`, `Failed`), thực thể `Shipment`, `ShipmentEvent`, hợp đồng sự kiện `ShipmentStatusChangedEvent`, DTOs và thuật toán sinh mã bưu gửi tự động chuẩn bưu chính `ITrackingCodeGenerator`.
- **Tuần 3:** Xây dựng tầng dữ liệu Persistence: Cấu hình `TrackingDbContext` (Entity Framework Core SQLite) với Fluent API ràng buộc Unique Index, Cascade Delete, cài đặt `TrackingService` và bộ kiểm thử tự động trên In-Memory SQLite.

---

## 2. Cấu trúc Solution C# (.NET)

```text
PostalTrackingSystem/
│
├── .gitignore
├── PostalTrackingSystem.slnx               # Solution file .NET
├── README.md                               # Báo cáo tổng quan dự án
│
├── src/
│   ├── PostalTracking.Core/                # Domain Entities, Enums, DTOs, Event Contracts
│   │   ├── Enums/ShipmentStatus.cs         # Created, InTransit, AtHub, Delivered, Failed
│   │   ├── Models/                         # Shipment, ShipmentEvent
│   │   ├── Events/                         # ShipmentStatusChangedEvent
│   │   ├── DTOs/                           # CreateShipmentRequest, AddShipmentEventRequest,...
│   │   ├── Interfaces/                     # ITrackingCodeGenerator, IMessagePublisher, ITrackingService
│   │   └── Services/                       # TrackingCodeGenerator
│   │
│   ├── PostalTracking.Infrastructure/      # Data Access & Persistence
│   │   ├── Data/TrackingDbContext.cs       # EF Core SQLite DbContext
│   │   └── Services/TrackingService.cs     # Nghiệp vụ bưu gửi & lịch sử hành trình
│   │
│   ├── PostalTracking.Api/                 # Tầng Web API (Khung dự án Tuần 1)
│   └── PostalTracking.NotificationService/ # Dịch vụ thông báo (Khung dự án Tuần 1)
│
├── tests/
│   └── PostalTracking.Tests/               # Unit Tests (xUnit)
│       ├── TrackingCodeGeneratorTests.cs   # Kiểm thử sinh mã vận đơn duy nhất
│       └── TrackingServiceTests.cs         # Kiểm thử tạo bưu gửi, cập nhật và lịch sử
│
└── BaoCao_8Tuan/                           # Tài liệu báo cáo chi tiết từng tuần
    ├── Tuan_01_Khao_Sat_Va_Kien_Truc_He_Thong.md
    ├── Tuan_02_Thiet_Ke_Domain_Models_Va_Sinh_Ma.md
    └── Tuan_03_Co_So_Du_Lieu_SQLite_Va_EF_Core.md
```

---

## 3. Chạy kiểm thử tự động (Unit Tests)

```bash
dotnet test
```

Bộ kiểm thử xUnit cho các tầng Core và Data Access đã hoàn thiện và đạt 100% Passed.
