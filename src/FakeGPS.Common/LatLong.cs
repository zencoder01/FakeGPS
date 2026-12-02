namespace FakeGPS.Common
{
    /// <summary>
    /// Container class for geolocation coordinates and optional motion/accuracy metadata.
    /// </summary>
    public class LatLong
    {
        /// <summary>
        /// Gets or sets the Latitude in degrees (-90 to 90).
        /// </summary>
        public double Latitude { get; set; }

        /// <summary>
        /// Gets or sets the Longitude in degrees (-180 to 180).
        /// </summary>
        public double Longitude { get; set; }

        /// <summary>
        /// Gets or sets the optional Altitude in meters above ellipsoid.
        /// </summary>
        public double? Altitude { get; set; }

        /// <summary>
        /// Gets or sets the optional horizontal accuracy / error radius in meters.
        /// </summary>
        public double? ErrorRadius { get; set; }

        /// <summary>
        /// Gets or sets the optional speed in knots.
        /// </summary>
        public double? Speed { get; set; }

        /// <summary>
        /// Gets or sets the optional true heading in degrees (0 to 360).
        /// </summary>
        public double? Heading { get; set; }
    }
}
