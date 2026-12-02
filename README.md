# FakeGPS (Revived for Windows 10/11)

A modernized fork of [juliankay/FakeGPS](https://github.com/juliankay/FakeGPS) — a virtual Windows UMDF Geolocation Sensor driver and .NET 8 CLI for providing GPS coordinates without physical GPS hardware.

## What's Fixed in v2.0

- **No more hardcoded `ROOT\UNKNOWN\0000` (`NullReferenceException`):** Coordinates are stored in `HKLM\SOFTWARE\FakeGPS` and synced to any dynamically discovered `Sensors\FakeGPS` PnP device instances.
- **No more WUDFHost crashes or memory leaks:** Fixed uninitialized/unreleased `PROPVARIANT` bugs and unsafe null dereferences in `GeolocationSensor.cpp`, and statically linked ATL so `atl140.dll` is never missing.
- **Live coordinate updates (no driver restart needed):** The sensor event thread polls for registry updates every second and raises `SENSOR_EVENT_DATA_UPDATED` automatically when coordinates change.
- **Locale-safe parsing:** Both the C++ driver (`_wcstod_l` with C locale) and C# CLI (`CultureInfo.InvariantCulture`) parse/format decimals consistently regardless of Windows regional settings.
- **Altitude, Accuracy, Speed, Heading:** All four optional fields can be set via CLI flags and are reported by the sensor.
- **Modern Windows 10/11 Location API:** CLI upgraded from .NET Framework 4.5.2 (`System.Device.Location`) to .NET 8 (`Windows.Devices.Geolocation.Geolocator`) with real async timeouts and clear permission diagnostics.
- **Clean Windows 10/11 INF + Automated CI:** Removed deprecated UMDF 1.x coinstaller entries; GitHub Actions builds, catalogs (`Inf2Cat`), test-signs, tests, and packages `FakeGPS-win-x64.zip` on every push.

## Requirements

1. Windows 10 or Windows 11 (x64)
2. Test Signing Mode enabled (`bcdedit /set testsigning on` + reboot; incompatible with Secure Boot)
3. Windows Location Services enabled (*Settings → Privacy & security → Location*)

## Installation

1. Download `FakeGPS-win-x64.zip` from the latest GitHub Actions run (or Release) and extract it.
2. Open an **Administrator PowerShell** in the extracted folder and run:
   ```powershell
   .\install.ps1
   ```
   This trusts `FakeGPS-TestCert.cer`, stages `FakeGPS.inf` into the Driver Store, and guides/creates the `Sensors\FakeGPS` virtual sensor device.

## CLI Usage

Run from an **Administrator** terminal when setting coordinates or restarting the device:

```powershell
# Set latitude & longitude (updates live within ~1s)
.\FakeGPS.exe -s 51.51786,-0.102216

# Set with optional altitude, accuracy, speed, and heading
.\FakeGPS.exe -s -15.3875,28.3228 --altitude 1277 --accuracy 3 --speed 0 --heading 90

# Read current location from registry and Windows Location API
.\FakeGPS.exe -g

# Inspect discovered PnP devices and stored coordinates
.\FakeGPS.exe --status

# Force-restart the FakeGPS sensor device if needed
.\FakeGPS.exe -r
```

## Uninstall

```powershell
.\uninstall.ps1
```

## Building

All builds run automatically in GitHub Actions (`.github/workflows/ci.yml`) using Microsoft's official WDK NuGet packages (`Microsoft.Windows.WDK.x64`) and .NET 8 SDK.
