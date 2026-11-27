# BÁO CÁO TIẾN ĐỘ TUẦN 01: KHẢO SÁT BÀI TOÁN & THIẾT KẾ KIẾN TRÚC HỆ THỐNG

- **Học phần:** Phát triển Hệ thống Phân tán & Ứng dụng Hướng Dịch vụ
- **Đề tài 08:** Hệ thống theo dõi bưu gửi (Postal Tracking System)
- **Thời gian thực hiện:** Tuần 1

---

## 1. Mục tiêu tuần 1
- Tìm hiểu và khảo sát bài toán thực tế về quản lý và theo dõi hành trình của bưu gửi trong ngành logistics / bưu chính.
- Phân tích chi tiết các yêu cầu chức năng (Functional Requirements) và phi chức năng (Non-Functional Requirements).
- Thiết kế kiến trúc tổng thể của hệ thống dựa trên mô hình Hướng sự kiện (Event-Driven Architecture) với Message Broker (RabbitMQ) và Real-time Notification (SignalR).
- Lựa chọn nền tảng công nghệ phù hợp (.NET 10, C#, EF Core SQLite, RabbitMQ.Client 7.x, SignalR).
- Khởi tạo cấu trúc giải pháp (Solution) và phân chia các dự án thành phần theo chuẩn kiến trúc phân tầng (Clean / Layered Architecture).

---

## 2. Phân tích yêu cầu bài toán

### 2.1. Yêu cầu chức năng
1. **Quản lý bưu gửi:** Khởi tạo bưu gửi mới với thông tin người gửi, người nhận, số điện thoại, địa chỉ và vị trí tiếp nhận ban đầu.
2. **Sinh mã theo dõi tự động:** Sinh mã bưu gửi duy nhất (Tracking Code) theo quy chuẩn bưu chính (ví dụ: tiền tố quốc gia `VN` kèm ngày tháng và chuỗi ngẫu nhiên).
3. **Cập nhật hành trình bưu gửi:** Hỗ trợ nhân viên điều phối / bưu cục (Operator Client) cập nhật trạng thái và vị trí xử lý của bưu gửi.
4. **Hỗ trợ các trạng thái vòng đời tối thiểu:**
   - `Created`: Đã tiếp nhận và tạo bưu gửi trên hệ thống.
   - `InTransit`: Đang được vận chuyển trên đường giữa các kho.
   - `AtHub`: Đã cập cảng / nhập kho trung chuyển để phân loại.
   - `Delivered`: Đã giao hàng thành công đến tay người nhận.
   - `Failed`: Giao hàng thất bại (khách không liên lạc được, địa chỉ sai, sự cố...).
5. **Lưu vết lịch sử hành trình:** Lưu trữ từng mốc thời gian, vị trí, người xử lý và mô tả sự kiện.
6. **Phát sự kiện bất đồng bộ:** Khi trạng thái bưu gửi thay đổi, hệ thống phát sinh sự kiện lên Message Broker (RabbitMQ).
7. **Dịch vụ thông báo (Notification Service):** Lắng nghe sự kiện từ hàng đợi RabbitMQ, ghi nhận thông báo và gửi ngay lập tức tới khách hàng đang theo dõi (Customer Client).
8. **Tra cứu trực tuyến:** Cho phép khách hàng tra cứu trạng thái hiện tại và toàn bộ lịch sử lộ trình.

### 2.2. Yêu cầu phi chức năng
- **Tính phi kết nối & Bất đồng bộ (Decoupling & Asynchronous):** Tracking API không được phụ thuộc trực tiếp vào thời gian xử lý của Notification Service. Dù Notification Service có tạm dừng hoặc mạng chập chờn, API vẫn phải ghi nhận thành công và RabbitMQ sẽ giữ tin nhắn trong hàng đợi đảm bảo không mất mát dữ liệu (Message Durability).
- **Tính mở rộng (Scalability):** Dễ dàng mở rộng thêm nhiều worker tiêu thụ sự kiện (Horizontal Pod Autoscaling).
- **Tính toàn vẹn & Hiệu năng cao:** Sử dụng SQLite kết hợp Entity Framework Core cho phép khởi chạy ngay mà không cần cài đặt máy chủ SQL cồng kềnh.

---

## 3. Thiết kế kiến trúc hệ thống

Sơ đồ luồng dữ liệu và tương tác giữa các thành phần theo đúng yêu cầu đề tài:

```text
+-------------------+        HTTP POST / GET        +-----------------------------------+
|  Operator Client  | ----------------------------> |       Tracking API (Port 5000)    |
| (Nhân viên bưu cục|                               |       (ASP.NET Core Web API)      |
+-------------------+                               +-----------------------------------+
                                                              |                 |
                                                 Ghi dữ liệu  |                 | Phát sự kiện
                                                 (EF Core)    v                 v (AMQP Direct)
                                                    +-------------+     +-------------------+
                                                    |   SQLite    |     |     RabbitMQ      |
                                                    |  Database   |     |  (Exchange/Queue) |
                                                    +-------------+     +-------------------+
                                                                                  |
                                                                        Tiêu thụ  |
                                                                        tin nhắn  v
+-------------------+       SignalR WebSocket       +-----------------------------------+
|  Customer Client  | <---------------------------- |   Notification Service (Port 5100)|
| (Khách hàng nhận) |                               |      (Background Consumer)        |
+-------------------+                               +-----------------------------------+
```

---

## 4. Thiết lập Solution & Phân chia dự án

Khởi tạo Solution `PostalTrackingSystem.sln` với cấu trúc 5 dự án rõ ràng:

1. **`PostalTracking.Core` (Class Library):**
   - Chứa Domain Entities: `Shipment`, `ShipmentEvent`.
   - Chứa Enums: `ShipmentStatus`.
   - Chứa Event Contracts: `ShipmentStatusChangedEvent`.
   - Chứa DTOs và Abstractions: `IMessagePublisher`, `ITrackingCodeGenerator`.

2. **`PostalTracking.Infrastructure` (Class Library):**
   - Quản lý tầng truy xuất dữ liệu: `TrackingDbContext` (Entity Framework Core SQLite).
   - Tầng Message Broker: `RabbitMQMessagePublisher` và `InMemoryEventChannel`.
   - Triển khai nghiệp vụ: `TrackingService`.

3. **`PostalTracking.Api` (ASP.NET Core Web API - Port 5000):**
   - Cung cấp các endpoints RESTful phục vụ Operator Client: `POST /shipments`, `GET /shipments/{trackingCode}`, `POST /shipments/{trackingCode}/events`, `GET /shipments/{trackingCode}/history`.
   - Cung cấp Swagger Documentation (`/swagger`) và Web UI.

4. **`PostalTracking.NotificationService` (ASP.NET Core Web / Worker - Port 5100):**
   - `RabbitMQNotificationConsumer` chạy ngầm lắng nghe Queue `postal.shipment.status.changed`.
   - `NotificationHub` (SignalR) phát thông báo tới Customer Client.

5. **`PostalTracking.Tests` (xUnit Test Project):**
   - Bộ kiểm thử tự động cho toàn bộ giải pháp.

---

## 5. Kết quả đạt được trong Tuần 1
- [x] Hoàn thiện bản đặc tả yêu cầu chức năng và phi chức năng.
- [x] Thiết kế hoàn chỉnh sơ đồ kiến trúc hệ thống phân tán hướng sự kiện.
- [x] Khởi tạo thành công Solution C# .NET và 5 projects thành phần liên kết chặt chẽ.
- [x] Cấu hình file `docker-compose.yml` cho RabbitMQ 3 Management.

---

## 6. Kế hoạch Tuần 2
- Thiết kế chi tiết Enums, Domain Models, Event Contracts trong dự án `PostalTracking.Core`.
- Thiết kế hệ thống DTOs cho các thao tác Tạo, Cập nhật, Tra cứu.
- Xây dựng thuật toán sinh mã vận đơn tự động chuẩn bưu chính và viết Unit Tests kiểm thử.
