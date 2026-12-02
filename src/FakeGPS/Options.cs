namespace FakeGPS
{
    using CommandLine;

    /// <summary>
    /// Command Line Options class.
    /// </summary>
    internal class Options
    {
        /// <summary>
        /// Gets or sets the value for setting the location ("lat,lon").
        /// </summary>
        [Option('s', "set", HelpText = "Set the location as <latitude>,<longitude> (e.g. 51.51786,-0.102216).")]
        public string? LatLong { get; set; }

        /// <summary>
        /// Gets or sets optional altitude in meters.
        /// </summary>
        [Option("altitude", HelpText = "Optional altitude in meters (used with --set).")]
        public double? Altitude { get; set; }

        /// <summary>
        /// Gets or sets optional accuracy / error radius in meters.
        /// </summary>
        [Option("accuracy", HelpText = "Optional accuracy / error radius in meters (used with --set, default 5).")]
        public double? Accuracy { get; set; }

        /// <summary>
        /// Gets or sets optional speed in knots.
        /// </summary>
        [Option("speed", HelpText = "Optional speed in knots (used with --set).")]
        public double? Speed { get; set; }

        /// <summary>
        /// Gets or sets optional true heading in degrees (0-360).
        /// </summary>
        [Option("heading", HelpText = "Optional true heading in degrees (used with --set).")]
        public double? Heading { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to get the location from Windows Location API.
        /// </summary>
        [Option('g', "get", HelpText = "Get the current location from the Windows Location API and stored registry.")]
        public bool Get { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to restart the FakeGPS driver device instance.
        /// </summary>
        [Option('r', "restart", HelpText = "Restart the FakeGPS sensor device via pnputil (requires Admin).")]
        public bool Restart { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether to show driver status and discovered instances.
        /// </summary>
        [Option("status", HelpText = "Show discovered FakeGPS PnP device instances and stored coordinates.")]
        public bool Status { get; set; }
    }
}