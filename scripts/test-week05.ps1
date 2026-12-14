param([string]$BaseUrl = 'http://localhost:8087')
$ErrorActionPreference = 'Stop'
function Assert-True($condition, [string]$message) {
    if (-not $condition) { throw $message }
    Write-Host "PASS: $message" -ForegroundColor Green
}
function New-Trip([int]$userId) {
    Invoke-RestMethod "$BaseUrl/trips" -Method Post -ContentType 'application/json' -Body (@{userId=$userId;pickupLocation='ICTU';destination='Thai Nguyen'} | ConvertTo-Json)
}
function Get-Trip([int]$id) { Invoke-RestMethod "$BaseUrl/trips/$id" }
function Set-Status([int]$id,[string]$status) {
    Invoke-RestMethod "$BaseUrl/trips/$id/status" -Method Patch -ContentType 'application/json' -Body (@{status=$status} | ConvertTo-Json)
}
function Wait-Status([int]$id,[string]$status) {
    for($i=0;$i -lt 30;$i++) {
        $trip=Get-Trip $id
        if($trip.status -eq $status){ return $trip }
        Start-Sleep -Seconds 1
    }
    throw "Trip $id did not reach $status"
}
$available=@(Invoke-RestMethod "$BaseUrl/drivers/available")
Assert-True ($available.Count -eq 2) 'Can dung co so du lieu thu nghiem co dung 2 tai xe ranh'
$a=New-Trip 1
$b=New-Trip 2
$a=Wait-Status $a.id 'Matched'
$b=Wait-Status $b.id 'Matched'
Assert-True ($a.driverId -ne $b.driverId) 'Khong trung tai xe'
$c=New-Trip 1
Start-Sleep -Seconds 4
Assert-True ((Get-Trip $c.id).status -eq 'Requested') 'Het tai xe thi cho'
$rejected=$false
try { Set-Status $a.id 'Completed' | Out-Null } catch {
    if ([int]$_.Exception.Response.StatusCode -ne 409) { throw }
    $rejected=$true
}
Assert-True $rejected 'Tu choi chuyen trang thai sai'
Set-Status $a.id 'InProgress' | Out-Null
Set-Status $a.id 'Completed' | Out-Null
$c=Wait-Status $c.id 'Matched'
Assert-True ($c.driverId -eq $a.driverId) 'Chuyen cho duoc ghep sau khi giai phong tai xe'
Set-Status $b.id 'Cancelled' | Out-Null
Set-Status $c.id 'Cancelled' | Out-Null
Assert-True (@(Invoke-RestMethod "$BaseUrl/drivers/available").Count -eq 2) 'Giai phong du hai tai xe'
Write-Host 'Hoan thanh kiem thu tuan 5.'
