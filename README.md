# HỆ THỐNG ĐẶT CHUYẾN XE VÀ PHÂN PHỐI TÀI XẾ

## Thông tin sinh viên

| Nội dung | Thông tin |
|---|---|
| Họ và tên | Nguyễn Hồng Ngọc |
| Mã sinh viên | dtc245200216 |
| Lớp | CNTT K23A |
| Đề tài | 17 – Hệ thống đặt chuyến xe và phân phối tài xế |
| Học phần | Phát triển ứng dụng phân tán |

## Giới thiệu dự án

DistributedTripBooking là hệ thống đặt chuyến xe phân tán, cho phép hành khách đặt xe, theo dõi trạng thái chuyến đi và được tự động phân phối tài xế đang rảnh. Hệ thống sử dụng ASP.NET Core Minimal API (.NET 10), PostgreSQL, RabbitMQ, SignalR, giao diện Web và Docker Compose để triển khai các thành phần.

## Tiến độ tuần 1–4
- Tuần 1: Solution .NET 10, PostgreSQL, dữ liệu mẫu.
- Tuần 2: 5 API REST.
- Tuần 3: RabbitMQ, Publisher và Consumer.
- Tuần 4: Ghép tài xế bằng transaction, khóa dòng và quét chuyến đang chờ.

## Khởi chạy phát triển (chạy API và Worker ngoài Docker)
```powershell
docker compose up -d
dotnet build -c Release
dotnet run --project src/Trip.Api
```
Mở PowerShell khác: `dotnet run --project src/Matching.Worker`.
API: http://localhost:8087. RabbitMQ Management: http://localhost:15673 (trip / trip_dev, chỉ dùng phát triển cục bộ).

```powershell
$body = @{userId=1;pickupLocation='ICTU';destination='Thai Nguyen'} | ConvertTo-Json
$t = Invoke-RestMethod http://localhost:8087/trips -Method Post -ContentType application/json -Body $body
Start-Sleep -Seconds 4
Invoke-RestMethod "http://localhost:8087/trips/$($t.id)"
Invoke-RestMethod http://localhost:8087/drivers/available
```
Đã rà soát tĩnh, chưa xác nhận build hoặc chạy thực tế. Cơ sở dữ liệu hiện dùng EnsureCreated; hướng dẫn Docker hóa toàn hệ thống ở mục tuần 8.

## Tuần 5 – Quản lý vòng đời chuyến xe
- Requested → Matched (chỉ Worker thực hiện).
- Matched → InProgress → Completed.
- Requested hoặc Matched → Cancelled.
- Completed và Cancelled là trạng thái kết thúc.
- Hoàn thành hoặc hủy chuyến đã ghép sẽ giải phóng tài xế trong cùng transaction.
- Worker kiểm tra lại chuyến Requested mỗi 3 giây khi kết nối broker hoạt động.
- TripStatusChanged là hợp đồng sự kiện chung; tuần 5 tạo sự kiện và ghi log sau khi lưu thành công. Phát sự kiện qua RabbitMQ và SignalR thuộc tuần 6.

### Kiểm thử tuần 5
Chạy API và Worker trước, sử dụng cơ sở dữ liệu thử nghiệm riêng chưa có chuyến đang hoạt động:
```powershell
powershell -ExecutionPolicy Bypass -File scripts/test-week05.ps1
```
Script kiểm tra hết tài xế, giải phóng tài xế, ghép chuyến chờ, hủy chuyến và từ chối trạng thái sai. Script chưa được chạy trong môi trường thực tế.

## Tuần 6 – Thông báo thời gian thực
API và Worker phát TripStatusChanged sau khi lưu DB qua exchange fanout trip.status. API nhận sự kiện và chuyển tiếp qua SignalR /hubs/trips. Client gọi JoinTrip(id), nhận TripStatusChanged và gọi LeaveTrip(id) khi rời màn hình. Sau khi kết nối lại cần đăng ký nhóm và GET /trips/{id} để đồng bộ. Thông báo là best-effort, chưa có outbox hoặc xác thực nhóm; chỉ dùng môi trường học tập. Chưa chạy build thực tế.

## Tuần 7 – Giao diện Web đặt xe và theo dõi thời gian thực
- Web tiếng Việt được phục vụ trực tiếp từ Trip.Api tại http://localhost:8087/web/index.html (trang gốc chuyển hướng đến đây).
- Chọn hành khách từ PostgreSQL, tạo chuyến, xem lịch sử, xem số tài xế rảnh, bắt đầu, hoàn thành hoặc hủy chuyến theo quy tắc tuần 5.
- Mỗi chuyến đang chọn đăng ký nhóm SignalR qua WebSocket (JSON protocol, không dùng CDN); khi nhận sự kiện hoặc kết nối lại, tải dữ liệu thật từ API. Đồng bộ dự phòng mỗi 5 giây.
- Không có đăng nhập/phân quyền; chỉ chạy cục bộ với dữ liệu mẫu. Chưa có thanh toán hoặc bản đồ.

### Kiểm thử tuần 7
1. Chạy Docker Compose, Trip.Api và Matching.Worker theo hướng dẫn trên.
2. Mở http://localhost:8087/; chọn hành khách, nhập điểm đón và điểm đến, bấm Đặt chuyến xe.
3. Chọn chuyến vừa tạo; xác nhận trạng thái chuyển từ Requested sang Matched và có mã tài xế.
4. Mở cùng chuyến ở hai tab; bắt đầu rồi hoàn thành chuyến ở tab đầu, kiểm tra tab còn lại tự cập nhật. Kiểm tra hủy chuyến đang chờ hoặc đã ghép.
5. Tạm ngắt mạng WebSocket rồi kết nối lại; giao diện tải lại dữ liệu từ API. Không xóa dữ liệu đang sử dụng.

Kiểm thử cú pháp JavaScript bằng Node.js; cần chạy lại kiểm thử tích hợp .NET 10, RabbitMQ, PostgreSQL và trình duyệt trên máy phát triển.

## Tuần 8 – Docker hóa và triển khai toàn hệ thống

- Dockerfile nhiều giai đoạn cho Trip.Api (gồm Frontend và SignalR) và Matching.Worker.
- Docker Compose quản lý 4 dịch vụ: db, rabbitmq, api, worker. Profile full bật cả hai ứng dụng .NET; không bật profile thì chỉ chạy PostgreSQL và RabbitMQ để phát triển như các tuần trước.
- API và Worker kết nối qua tên dịch vụ db và rabbitmq trên mạng Compose, không dùng localhost trong container.
- Kiểm tra sức khỏe PostgreSQL, RabbitMQ và API; Worker khởi động sau khi API sẵn sàng và đã tạo cơ sở dữ liệu. Container tự khởi động lại khi tiến trình dừng bất thường.
- Dữ liệu PostgreSQL và RabbitMQ được giữ trong các volume hiện có. Các cổng được bind vào 127.0.0.1 vì Web hiện chưa có xác thực; thông tin đăng nhập mẫu chỉ dùng phát triển cục bộ.

### Chạy cả hệ thống bằng Docker

Yêu cầu Docker Desktop đang chạy Linux containers. Dừng API và Worker đang chạy ngoài Docker trước để tránh trùng cổng và ghép chuyến trong quá trình kiểm thử.

```powershell
docker compose --profile full up -d --build
docker compose --profile full ps
docker compose --profile full logs -f api worker
```

Mở Web ở http://localhost:8087. Nhấn Ctrl+C để thoát xem log (không dừng container).

| Dịch vụ | Cổng trên máy | Cổng trong container |
|---|---:|---:|
| Trip.Api (REST + Web + SignalR) | 8087 | 8080 |
| PostgreSQL | 5435 | 5432 |
| RabbitMQ AMQP | 5673 | 5672 |
| RabbitMQ Management | 15673 | 15672 |

Worker chạy nền, không mở cổng HTTP.

Nếu cổng máy bị trùng, đặt biến môi trường TRIP_API_PORT, TRIP_DB_PORT, TRIP_AMQP_PORT hoặc TRIP_RABBITMQ_UI_PORT trước khi chạy Compose. Ví dụ, trong PowerShell: `$env:TRIP_API_PORT = '8089'`. Khi thay cổng API, mở Web và chạy script kiểm tra với cổng mới. Khi chạy API/Worker ngoài Docker, cần đồng bộ cấu hình appsettings hoặc biến môi trường với cổng DB và AMQP đã đổi.

### Kiểm tra trạng thái và nhật ký

```powershell
Invoke-RestMethod http://localhost:8087/health
Invoke-RestMethod http://localhost:8087/health/ready
powershell -ExecutionPolicy Bypass -File scripts/test-week08.ps1
```

- /health xác nhận API đang phản hồi.
- /health/ready kiểm tra kết nối PostgreSQL và RabbitMQ, trả HTTP 503 nếu một trong hai chưa sẵn sàng. Không kiểm tra riêng consumer Worker hay việc thông báo đến từng client.
- Smoke test tuần 8 kiểm tra container, Web, dữ liệu hành khách và SignalR negotiation; không tạo hoặc xóa chuyến. Dùng script tuần 5 trên cơ sở dữ liệu thử nghiệm riêng và kiểm thử hai tab ở tuần 7 để kiểm tra nghiệp vụ.
- Nếu dependency bị gián đoạn, xem log và kiểm tra lại readiness sau khi khôi phục.

Dừng toàn bộ hệ thống mà vẫn giữ dữ liệu:

```powershell
docker compose --profile full down
```

Không thêm -v nếu muốn giữ dữ liệu. Chưa xác nhận build image hoặc chạy Docker thực tế; cần kiểm thử tích hợp ở tuần 9.
