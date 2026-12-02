namespace FakeGPS.Common
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Runtime.Versioning;
    using System.Security;
    using Microsoft.Win32;

    /// <summary>
    /// Helper for reading and writing FakeGPS settings in the Windows Registry.
    /// </summary>
    [SupportedOSPlatform("windows")]
    public static class RegistryHelper
    {
        /// <summary>
        /// Primary global registry path read by FakeGPS v2+ driver.
        /// </summary>
        public const string GlobalRegistryPath = @"SOFTWARE\FakeGPS";

        private const string EnumRootPath = @"SYSTEM\CurrentControlSet\Enum\ROOT";
        private const string FakeGpsHardwareId = @"Sensors\FakeGPS";

        internal const string LatitudeProperty = @"SENSOR_PROPERTY_LATITUDE";
        internal const string LongitudeProperty = @"SENSOR_PROPERTY_LONGITUDE";
        internal const string AltitudeProperty = @"SENSOR_PROPERTY_ALTITUDE";
        internal const string ErrorRadiusProperty = @"SENSOR_PROPERTY_ERROR_RADIUS";
        internal const string SpeedProperty = @"SENSOR_PROPERTY_SPEED";
        internal const string HeadingProperty = @"SENSOR_PROPERTY_HEADING";

        /// <summary>
        /// Writes location settings to HKLM\SOFTWARE\FakeGPS and any discovered FakeGPS PnP device parameter keys.
        /// </summary>
        /// <param name="latLong">The location to persist.</param>
        /// <returns>The list of registry paths updated.</returns>
        public static IReadOnlyList<string> SetLatLong(LatLong latLong)
        {
            if (latLong == null)
            {
                throw new ArgumentNullException(nameof(latLong));
            }

            if (double.IsNaN(latLong.Latitude) || latLong.Latitude < -90.0 || latLong.Latitude > 90.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latLong), "Latitude must be between -90 and 90.");
            }

            if (double.IsNaN(latLong.Longitude) || latLong.Longitude < -180.0 || latLong.Longitude > 180.0)
            {
                throw new ArgumentOutOfRangeException(nameof(latLong), "Longitude must be between -180 and 180.");
            }

            var updatedPaths = new List<string>();

            try
            {
                using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var globalKey = baseKey.CreateSubKey(GlobalRegistryPath, writable: true))
                {
                    if (globalKey == null)
                    {
                        throw new InvalidOperationException($@"Unable to open or create HKLM\{GlobalRegistryPath}.");
                    }

                    WriteLocationValues(globalKey, latLong);
                    updatedPaths.Add($@"HKLM\{GlobalRegistryPath}");
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new UnauthorizedAccessException(
                    $@"Access denied writing to HKLM\{GlobalRegistryPath}. Run FakeGPS from an elevated (Administrator) terminal.",
                    ex);
            }
            catch (SecurityException ex)
            {
                throw new UnauthorizedAccessException(
                    $@"Access denied writing to HKLM\{GlobalRegistryPath}. Run FakeGPS from an elevated (Administrator) terminal.",
                    ex);
            }

            // Also sync any installed PnP device parameter keys for compatibility with older driver instances.
            foreach (var deviceParamPath in FindFakeGpsDeviceParameterPaths())
            {
                try
                {
                    using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                    using (var key = baseKey.CreateSubKey(deviceParamPath, writable: true))
                    {
                        if (key != null)
                        {
                            WriteLocationValues(key, latLong);
                            updatedPaths.Add($@"HKLM\{deviceParamPath}");
                        }
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    // Device Parameters under Enum\ROOT may be SYSTEM-owned on Windows 10/11; HKLM\SOFTWARE\FakeGPS handles it.
                }
                catch (SecurityException)
                {
                }
            }

            return updatedPaths;
        }

        /// <summary>
        /// Reads the currently stored FakeGPS location from HKLM\SOFTWARE\FakeGPS (or legacy PnP device parameters).
        /// </summary>
        /// <returns>The stored <see cref="LatLong"/>, or null if not yet configured.</returns>
        public static LatLong? GetStoredLocation()
        {
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            {
                using (var globalKey = baseKey.OpenSubKey(GlobalRegistryPath, writable: false))
                {
                    var fromGlobal = ReadLocationValues(globalKey);
                    if (fromGlobal != null)
                    {
                        return fromGlobal;
                    }
                }

                foreach (var deviceParamPath in FindFakeGpsDeviceParameterPaths())
                {
                    using (var devKey = baseKey.OpenSubKey(deviceParamPath, writable: false))
                    {
                        var fromDev = ReadLocationValues(devKey);
                        if (fromDev != null)
                        {
                            return fromDev;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// Discovers PnP device instance IDs matching Sensors\FakeGPS under HKLM\SYSTEM\CurrentControlSet\Enum\ROOT.
        /// </summary>
        public static IReadOnlyList<string> FindFakeGpsInstanceIds()
        {
            var results = new List<string>();
            using (var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var rootKey = baseKey.OpenSubKey(EnumRootPath, writable: false))
            {
                if (rootKey == null)
                {
                    return results;
                }

                foreach (var enumeratorName in rootKey.GetSubKeyNames())
                {
                    using (var enumKey = rootKey.OpenSubKey(enumeratorName, writable: false))
                    {
                        if (enumKey == null)
                        {
                            continue;
                        }

                        foreach (var instanceName in enumKey.GetSubKeyNames())
                        {
                            using (var instanceKey = enumKey.OpenSubKey(instanceName, writable: false))
                            {
                                if (instanceKey == null)
                                {
                                    continue;
                                }

                                if (IsFakeGpsInstance(instanceKey))
                                {
                                    results.Add($@"ROOT\{enumeratorName}\{instanceName}");
                                }
                            }
                        }
                    }
                }
            }

            return results;
        }

        private static IEnumerable<string> FindFakeGpsDeviceParameterPaths()
        {
            foreach (var instanceId in FindFakeGpsInstanceIds())
            {
                yield return $@"SYSTEM\CurrentControlSet\Enum\{instanceId}\Device Parameters\FakeGPS";
            }
        }

        private static bool IsFakeGpsInstance(RegistryKey instanceKey)
        {
            var hardwareIds = instanceKey.GetValue("HardwareID") as string[];
            if (hardwareIds != null)
            {
                foreach (var id in hardwareIds)
                {
                    if (string.Equals(id, FakeGpsHardwareId, StringComparison.OrdinalIgnoreCase) ||
                        id.IndexOf("FakeGPS", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                }
            }

            var deviceDesc = instanceKey.GetValue("DeviceDesc") as string;
            if (!string.IsNullOrEmpty(deviceDesc) &&
                deviceDesc.IndexOf("FakeGPS", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            return false;
        }

        private static void WriteLocationValues(RegistryKey key, LatLong latLong)
        {
            key.SetValue(LatitudeProperty, latLong.Latitude.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);
            key.SetValue(LongitudeProperty, latLong.Longitude.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);

            if (latLong.Altitude.HasValue)
            {
                key.SetValue(AltitudeProperty, latLong.Altitude.Value.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);
            }

            if (latLong.ErrorRadius.HasValue)
            {
                key.SetValue(ErrorRadiusProperty, latLong.ErrorRadius.Value.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);
            }

            if (latLong.Speed.HasValue)
            {
                key.SetValue(SpeedProperty, latLong.Speed.Value.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);
            }

            if (latLong.Heading.HasValue)
            {
                key.SetValue(HeadingProperty, latLong.Heading.Value.ToString("G17", CultureInfo.InvariantCulture), RegistryValueKind.String);
            }
        }

        private static LatLong? ReadLocationValues(RegistryKey? key)
        {
            if (key == null)
            {
                return null;
            }

            if (!TryReadDouble(key, LatitudeProperty, out var lat) ||
                !TryReadDouble(key, LongitudeProperty, out var lon))
            {
                return null;
            }

            return new LatLong
            {
                Latitude = lat,
                Longitude = lon,
                Altitude = TryReadDouble(key, AltitudeProperty, out var alt) ? alt : null,
                ErrorRadius = TryReadDouble(key, ErrorRadiusProperty, out var acc) ? acc : null,
                Speed = TryReadDouble(key, SpeedProperty, out var spd) ? spd : null,
                Heading = TryReadDouble(key, HeadingProperty, out var hdg) ? hdg : null,
            };
        }

        private static bool TryReadDouble(RegistryKey key, string valueName, out double result)
        {
            result = 0.0;
            var raw = key.GetValue(valueName);
            if (raw == null)
            {
                return false;
            }

            return double.TryParse(
                Convert.ToString(raw, CultureInfo.InvariantCulture),
                NumberStyles.Float | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture,
                out result);
        }
    }
}
