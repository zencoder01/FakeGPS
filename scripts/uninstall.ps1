#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Uninstalls the FakeGPS virtual geolocation sensor device and driver package.
#>
$ErrorActionPreference = "Stop"

$devices = Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object {
    $_.HardwareID -contains "Sensors\FakeGPS" -or $_.FriendlyName -like "*FakeGPS*"
}

foreach ($dev in $devices) {
    Write-Host "Removing device $($dev.InstanceId)..."
    pnputil /remove-device "$($dev.InstanceId)"
}

$drivers = pnputil /enum-drivers | Out-String
$blocks = $drivers -split "\r?\n\r?\n"
foreach ($b in $blocks) {
    if ($b -match "Original Name:\s+fakegps\.inf" -and $b -match "Published Name:\s+(oem\d+\.inf)") {
        $oem = $Matches[1]
        Write-Host "Deleting driver package $oem..."
        pnputil /delete-driver $oem /uninstall /force
    }
}

if (Test-Path "HKLM:\SOFTWARE\FakeGPS") {
    Remove-Item -Path "HKLM:\SOFTWARE\FakeGPS" -Recurse -Force
    Write-Host "Removed HKLM:\SOFTWARE\FakeGPS"
}

Write-Host "FakeGPS uninstalled."
