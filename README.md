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
Đã rà soát tĩnh, chưa xác nhận build hoặc chạy thực tế. Cơ sở dữ liệu hiện dùng EnsureCreated; Dockerfile toàn hệ thống và SignalR chưa hoàn thiện.
