# Distributed Trip Booking

## Week 04 - Driver matching
Prerequisites: .NET 10 SDK, Docker Desktop.

Run in PowerShell:
```powershell
docker compose up -d
dotnet build -c Release
dotnet run --project src/Trip.Api
```
In a second terminal:
```powershell
dotnet run --project src/Matching.Worker
```
In a third terminal:
```powershell
$body = @{userId=1;pickupLocation="ICTU";destination="Thai Nguyen"} | ConvertTo-Json
$t = Invoke-RestMethod http://localhost:8087/trips -Method Post -ContentType application/json -Body $body
Start-Sleep -Seconds 4
Invoke-RestMethod "http://localhost:8087/trips/$($t.id)"
Invoke-RestMethod http://localhost:8087/drivers/available
Invoke-RestMethod http://localhost:8087/users/1/trips
```
Expected: first two trips get different drivers; subsequent trips remain Requested until a driver is released. Worker uses PostgreSQL row locks and periodic recovery of pending requests. RabbitMQ management: http://localhost:15673 (trip / trip_dev; development only).
API also supports PATCH /trips/{id}/status with JSON {"status":"InProgress"}, {"status":"Completed"}, or {"status":"Cancelled"} subject to valid transitions.
Database uses EnsureCreated for this preliminary version. Migration, full service Dockerfiles, SignalR, client and final resilience/testing remain future milestones. Build and runtime results have not yet been verified.
