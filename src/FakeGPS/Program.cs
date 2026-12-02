namespace FakeGPS
{
    using System;
    using System.Diagnostics;
    using System.Globalization;
    using System.Runtime.Versioning;
    using System.Threading.Tasks;
    using CommandLine;
    using FakeGPS.Common;

    /// <summary>
    /// The FakeGPS Command Line Program.
    /// </summary>
    [SupportedOSPlatform("windows10.0.10240.0")]
    internal static class Program
    {
        public static async Task<int> Main(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                ConsoleHelper.WriteHeader();
                ConsoleHelper.WriteHelp();
                return 0;
            }

            var parser = new Parser(with =>
            {
                with.HelpWriter = Console.Out;
                with.CaseInsensitiveEnumValues = true;
            });

            var result = parser.ParseArguments<Options>(args);
            var exitCode = 1;

            await result.MapResult(
                async options =>
                {
                    try
                    {
                        var didWork = false;

                        if (!string.IsNullOrWhiteSpace(options.LatLong))
                        {
                            didWork = true;
                            var latLong = GeolocationHelper.ToLatLong(options.LatLong);
                            latLong.Altitude = options.Altitude;
                            latLong.ErrorRadius = options.Accuracy;
                            latLong.Speed = options.Speed;
                            latLong.Heading = options.Heading;

                            var updatedPaths = RegistryHelper.SetLatLong(latLong);

                            Console.WriteLine("Location updated in registry:");
                            ConsoleHelper.WriteLatLong(latLong);
                            foreach (var path in updatedPaths)
                            {
                                Console.WriteLine($"  -> {path}");
                            }
                        }

                        if (options.Restart)
                        {
                            didWork = true;
                            RestartFakeGpsDevices();
                        }

                        if (options.Status)
                        {
                            didWork = true;
                            PrintStatus();
                        }

                        if (options.Get)
                        {
                            didWork = true;
                            var stored = RegistryHelper.GetStoredLocation();
                            if (stored != null)
                            {
                                Console.WriteLine("Stored in FakeGPS registry:");
                                ConsoleHelper.WriteLatLong(stored);
                            }

                            var apiLoc = await GeolocationHelper.GetAsync().ConfigureAwait(false);
                            Console.WriteLine("Returned from Windows Location API:");
                            ConsoleHelper.WriteLatLong(apiLoc);
                        }

                        if (!didWork)
                        {
                            ConsoleHelper.WriteHeader();
                            ConsoleHelper.WriteHelp();
                        }

                        exitCode = 0;
                    }
                    catch (Exception ex)
                    {
                        ConsoleHelper.WriteError(ex.Message);
                        exitCode = 1;
                    }
                },
                _ =>
                {
                    exitCode = 1;
                    return Task.CompletedTask;
                }).ConfigureAwait(false);

            return exitCode;
        }

        private static void PrintStatus()
        {
            var instances = RegistryHelper.FindFakeGpsInstanceIds();
            Console.WriteLine($"FakeGPS PnP device instances found: {instances.Count}");
            foreach (var id in instances)
            {
                Console.WriteLine($"  - {id}");
            }

            var stored = RegistryHelper.GetStoredLocation();
            if (stored != null)
            {
                Console.WriteLine("Stored coordinates:");
                ConsoleHelper.WriteLatLong(stored);
            }
            else
            {
                Console.WriteLine("No coordinates stored yet in HKLM\\SOFTWARE\\FakeGPS.");
            }
        }

        private static void RestartFakeGpsDevices()
        {
            var instances = RegistryHelper.FindFakeGpsInstanceIds();
            if (instances.Count == 0)
            {
                Console.WriteLine("No FakeGPS device instances found to restart.");
                return;
            }

            foreach (var instanceId in instances)
            {
                Console.WriteLine($"Restarting {instanceId}...");
                var psi = new ProcessStartInfo
                {
                    FileName = "pnputil.exe",
                    Arguments = $"/restart-device \"{instanceId}\"",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    throw new InvalidOperationException("Failed to launch pnputil.exe.");
                }

                var stdout = proc.StandardOutput.ReadToEnd();
                var stderr = proc.StandardError.ReadToEnd();
                proc.WaitForExit();

                if (!string.IsNullOrWhiteSpace(stdout))
                {
                    Console.WriteLine(stdout.Trim());
                }

                if (proc.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            "pnputil /restart-device failed (exit {0}): {1}",
                            proc.ExitCode,
                            stderr.Trim()));
                }
            }
        }
    }
}
