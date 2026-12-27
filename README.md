# Đề tài 17 – Hệ thống đặt chuyến xe và phân phối tài xế

## Tiến độ tuần 1–4
- Tuần 1: Solution .NET 10, PostgreSQL, dữ liệu mẫu.
- Tuần 2: 5 API REST.
- Tuần 3: RabbitMQ, Publisher và Consumer.
- Tuần 4: Ghép tài xế bằng transaction, khóa dòng và quét chuyến đang chờ.

## Khởi chạy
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
Đã rà soát tĩnh, chưa xác nhận build hoặc chạy thực tế. Cơ sở dữ liệu hiện dùng EnsureCreated; Dockerfile toàn hệ thống chưa hoàn thiện.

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
