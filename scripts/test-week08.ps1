param([string]$BaseUrl = 'http://localhost:8087')
$ErrorActionPreference = 'Stop'
$BaseUrl = $BaseUrl.TrimEnd('/')
function Assert-True($condition, [string]$message) {
    if (-not $condition) { throw $message }
    Write-Host "PASS: $message" -ForegroundColor Green
}

$running = @(docker compose --profile full ps --status running --services)
if ($LASTEXITCODE -ne 0) { throw 'Khong the kiem tra Docker Compose' }
foreach ($name in @('db','rabbitmq','api','worker')) {
    Assert-True ($running -contains $name) "Container $name dang chay"
}

$live = Invoke-RestMethod "$BaseUrl/health"
Assert-True ($live.status -eq 'Healthy') 'Trip API phan hoi'
$ready = Invoke-RestMethod "$BaseUrl/health/ready"
Assert-True ($ready.status -eq 'Healthy' -and $ready.database -and $ready.rabbitmq) 'Ket noi PostgreSQL va RabbitMQ'
$web = Invoke-WebRequest "$BaseUrl/web/index.html" -UseBasicParsing
Assert-True ($web.StatusCode -eq 200 -and $web.Content -match 'id="booking"') 'Frontend Web duoc phuc vu'
$passengers = @(Invoke-RestMethod "$BaseUrl/passengers")
Assert-True ($passengers.Count -ge 1) 'Doc danh sach hanh khach tu PostgreSQL'
$hub = Invoke-RestMethod "$BaseUrl/hubs/trips/negotiate?negotiateVersion=1" -Method Post
Assert-True (-not [string]::IsNullOrEmpty($hub.connectionToken)) 'SignalR negotiation hoat dong'
Write-Host 'Hoan thanh smoke test tuan 8 (khong thay doi du lieu).'
