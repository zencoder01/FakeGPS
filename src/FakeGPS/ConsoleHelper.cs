namespace FakeGPS
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Reflection;
    using FakeGPS.Common;

    /// <summary>
    /// Console Helper Class.
    /// </summary>
    public static class ConsoleHelper
    {
        private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();

        /// <summary>
        /// Write the <see cref="LatLong"/> to the Console.
        /// </summary>
        public static void WriteLatLong(LatLong latLong)
        {
            if (latLong == null)
            {
                throw new ArgumentNullException(nameof(latLong));
            }

            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Lat:      {0}", latLong.Latitude));
            Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Long:     {0}", latLong.Longitude));

            if (latLong.Altitude.HasValue)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Altitude: {0} m", latLong.Altitude.Value));
            }

            if (latLong.ErrorRadius.HasValue)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Accuracy: {0} m", latLong.ErrorRadius.Value));
            }

            if (latLong.Speed.HasValue)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Speed:    {0} kn", latLong.Speed.Value));
            }

            if (latLong.Heading.HasValue)
            {
                Console.WriteLine(string.Format(CultureInfo.InvariantCulture, "  Heading:  {0} deg", latLong.Heading.Value));
            }
        }

        /// <summary>
        /// Write the Header to the Console.
        /// </summary>
        public static void WriteHeader()
        {
            Console.WriteLine($"FakeGPS CLI v{Assembly.GetName().Version}");
        }

        /// <summary>
        /// Write an Error to the Console in Red then restore the color.
        /// </summary>
        public static void WriteError(string message)
        {
            var color = Console.ForegroundColor;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Error.WriteLine($"Error: {message}");
            Console.ForegroundColor = color;
        }

        /// <summary>
        /// Write the Help file to the Console.
        /// </summary>
        public static void WriteHelp()
        {
            foreach (var line in ReadHelpResource())
            {
                Console.WriteLine(line);
            }
        }

        private static IEnumerable<string> ReadHelpResource()
        {
            var stream = Assembly.GetManifestResourceStream("FakeGPS.Resources.Help.txt");
            if (stream == null)
            {
                yield return "Usage: FakeGPS -s <lat,lon> [--altitude <m>] [--accuracy <m>] [--speed <kn>] [--heading <deg>] | -g | -r | --status";
                yield break;
            }

            using var reader = new StreamReader(stream);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                yield return line;
            }
        }
    }
}
