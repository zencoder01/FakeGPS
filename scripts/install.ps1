#Requires -RunAsAdministrator
<#
.SYNOPSIS
    Installs the FakeGPS virtual geolocation sensor driver on Windows 10/11 x64.
#>
[CmdletBinding()]
param(
    [string]$DriverDir = $PSScriptRoot
)

$ErrorActionPreference = "Stop"

$infPath = Join-Path $DriverDir "FakeGPS.inf"
$cerPath = Join-Path $DriverDir "FakeGPS-TestCert.cer"

if (-not (Test-Path $infPath)) {
    throw "FakeGPS.inf not found in $DriverDir"
}

Write-Host "[1/4] Checking Windows Test Signing mode..."
$bcd = bcdedit /enum "{current}" | Out-String
if ($bcd -notmatch "testsigning\s+Yes") {
    Write-Warning "Test Signing mode is NOT enabled. Run: bcdedit /set testsigning on && reboot, then re-run install.ps1."
    exit 1
}

if (Test-Path $cerPath) {
    Write-Host "[2/4] Trusting FakeGPS test certificate..."
    Import-Certificate -FilePath $cerPath -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
    Import-Certificate -FilePath $cerPath -CertStoreLocation Cert:\LocalMachine\TrustedPublisher | Out-Null
} else {
    Write-Warning "[2/4] FakeGPS-TestCert.cer not found; skipping certificate trust."
}

Write-Host "[3/4] Staging driver package in Windows Driver Store..."
pnputil /add-driver "$infPath" /install

Write-Host "[4/4] Creating root-enumerated Sensors\FakeGPS device (if not already present)..."
$existing = Get-PnpDevice -ErrorAction SilentlyContinue | Where-Object {
    $_.HardwareID -contains "Sensors\FakeGPS" -or $_.FriendlyName -like "*FakeGPS*"
}

if (-not $existing) {
    $devgen = Get-Command devgen.exe -ErrorAction SilentlyContinue
    if ($devgen) {
        & $devgen.Source /add /bus ROOT /hardwareid "Sensors\FakeGPS"
        pnputil /scan-devices
    } else {
        Write-Host ""
        Write-Host "Driver is staged in the Driver Store. To create the virtual sensor device:"
        Write-Host "  1. Open Device Manager (devmgmt.msc)"
        Write-Host "  2. Action -> Add legacy hardware -> Install manually -> Sensors -> Have Disk -> select $infPath"
    }
} else {
    Write-Host "FakeGPS device already present: $($existing.InstanceId)"
    pnputil /restart-device "$($existing.InstanceId)"
}

Write-Host ""
Write-Host "Done! Set coordinates with: .\FakeGPS.exe -s 51.51786,-0.102216"
