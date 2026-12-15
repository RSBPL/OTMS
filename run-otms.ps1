param([int]$Port = 5199, [switch]$Run)
$ErrorActionPreference = "SilentlyContinue"
for ($i=0; $i -lt 3; $i++) {
  Get-Process OTMS.Blazor | Stop-Process -Force
  $owning = Get-NetTCPConnection -LocalPort $Port | Select-Object -ExpandProperty OwningProcess -Unique
  foreach ($procId in $owning) { Stop-Process -Id $procId -Force }
  Start-Sleep -Milliseconds 800
  $still = Get-NetTCPConnection -LocalPort $Port | Select-Object -ExpandProperty OwningProcess -Unique
  $stillProc = Get-Process OTMS.Blazor
  if (-not $still -and -not $stillProc) { break }
}
$still = Get-NetTCPConnection -LocalPort $Port | Select-Object -ExpandProperty OwningProcess -Unique
if ($still) { Write-Error "Port $Port still in use by PID(s): $($still -join ', ')"; exit 1 }
Write-Host "OTMS stopped. Port $Port is free."
if ($Run) {
  Set-Location $PSScriptRoot
  dotnet run --no-build --urls "http://localhost:$Port"
}
