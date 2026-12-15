param(
  [int]$Port = 5199
)

$ErrorActionPreference = "SilentlyContinue"
$owning = Get-NetTCPConnection -LocalPort $Port | Select-Object -ExpandProperty OwningProcess -Unique
foreach ($pid in $owning) { Stop-Process -Id $pid -Force }
Get-Process OTMS.Blazor | Stop-Process -Force
Start-Sleep -Seconds 1

$still = Get-NetTCPConnection -LocalPort $Port | Select-Object -ExpandProperty OwningProcess -Unique
if ($still) {
  Write-Error "Port $Port is still in use by PID(s): $($still -join ', ')"
  exit 1
}
Write-Host "OTMS stopped. Port $Port is free. You can build/run now."
