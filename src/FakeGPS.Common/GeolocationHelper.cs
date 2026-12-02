namespace FakeGPS.Common
{
    using System;
    using System.Globalization;
    using System.Runtime.Versioning;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Windows.Devices.Geolocation;

    /// <summary>
    /// Static class to help with Geolocation parsing, validation, and querying the Windows Location API.
    /// </summary>
    public static class GeolocationHelper
    {
        private static readonly Regex LatLongRegex = new Regex(
            @"^\s*([-+]?\d{1,2}(?:\.\d+)?),\s*([-+]?\d{1,3}(?:\.\d+)?)\s*$",
            RegexOptions.Compiled);

        /// <summary>
        /// Checks whether a "lat,lon" string is well-formed and within valid geographic bounds.
        /// </summary>
        public static bool IsValid(string? latLong)
        {
            return TryParse(latLong, out _);
        }

        /// <summary>
        /// Attempts to parse a "lat,lon" string into a <see cref="LatLong"/>.
        /// </summary>
        public static bool TryParse(string? latLong, out LatLong? result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(latLong))
            {
                return false;
            }

            var match = LatLongRegex.Match(latLong);
            if (!match.Success)
            {
                return false;
            }

            if (!double.TryParse(match.Groups[1].Value, NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var lat) ||
                !double.TryParse(match.Groups[2].Value, NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var lon))
            {
                return false;
            }

            if (lat < -90.0 || lat > 90.0 || lon < -180.0 || lon > 180.0)
            {
                return false;
            }

            result = new LatLong
            {
                Latitude = lat,
                Longitude = lon,
            };

            return true;
        }

        /// <summary>
        /// Converts a location string to a <see cref="LatLong"/>.
        /// </summary>
        public static LatLong ToLatLong(string? latLong)
        {
            if (!TryParse(latLong, out var parsed) || parsed == null)
            {
                throw ErrorHelper.InvalidArguments(
                    "Invalid coordinates '{0}'. Expected format: <latitude>,<longitude> (e.g., 51.51786,-0.102216).",
                    latLong ?? string.Empty);
            }

            return parsed;
        }

        /// <summary>
        /// Queries the current location from the Windows 10/11 Geolocation API.
        /// </summary>
        [SupportedOSPlatform("windows10.0.10240.0")]
        public static async Task<LatLong> GetAsync(TimeSpan? timeout = null, CancellationToken cancellationToken = default)
        {
            var effectiveTimeout = timeout ?? TimeSpan.FromSeconds(5);

            var geolocator = new Geolocator
            {
                DesiredAccuracy = PositionAccuracy.High,
            };

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(effectiveTimeout);

            try
            {
                var pos = await geolocator.GetGeopositionAsync(
                    maximumAge: TimeSpan.Zero,
                    timeout: effectiveTimeout).AsTask(cts.Token).ConfigureAwait(false);

                var coord = pos.Coordinate.Point.Position;
                return new LatLong
                {
                    Latitude = coord.Latitude,
                    Longitude = coord.Longitude,
                    Altitude = coord.Altitude,
                    ErrorRadius = pos.Coordinate.Accuracy,
                    Speed = pos.Coordinate.Speed,
                    Heading = pos.Coordinate.Heading,
                };
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new InvalidOperationException(
                    "Windows Location Services denied access. Enable Settings > Privacy & security > Location > 'Location services' and 'Let desktop apps access your location'.",
                    ex);
            }
            catch (OperationCanceledException ex)
            {
                throw new TimeoutException(
                    $"Timed out after {effectiveTimeout.TotalSeconds:0.#}s waiting for Windows Location API. Ensure the FakeGPS driver is installed, started, and Location Services are enabled.",
                    ex);
            }
        }

        /// <summary>
        /// Synchronous wrapper for <see cref="GetAsync"/>.
        /// </summary>
        [SupportedOSPlatform("windows10.0.10240.0")]
        public static LatLong Get()
        {
            return GetAsync().GetAwaiter().GetResult();
        }
    }
}