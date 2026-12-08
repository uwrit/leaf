// Copyright (c) 2022, UW Medicine Research IT, University of Washington
// Developed by Nic Dobbins and Cliff Spital, CRIO Sean Mooney
// This Source Code Form is subject to the terms of the Mozilla Public
// License, v. 2.0. If a copy of the MPL was not distributed with this
// file, You can obtain one at http://mozilla.org/MPL/2.0/.
using System;
using System.IO;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;
using Serilog.Extensions.Hosting;
using Serilog.Extensions.Logging;
using Serilog.Formatting.Json;
using API.Options;

namespace API
{
    public class Program
    {
        public static int Main(string[] args)
        {
            Log.Logger = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .MinimumLevel.Debug()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .WriteTo.Console(
                    formatter: new JsonFormatter(),
                    restrictedToMinimumLevel: LogEventLevel.Information
                )
                .WriteTo.File(
                    formatter: new JsonFormatter(),
                    path: Path.Combine(Environment.GetEnvironmentVariable(Config.Logging.Directory), Config.Logging.FileTemplate),
                    restrictedToMinimumLevel: LogEventLevel.Information,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: null,
                    flushToDiskInterval: TimeSpan.FromSeconds(1))
                .CreateLogger();

            try
            {
                Log.Information("Starting Leaf's API v{Version}", Config.Version);
                CreateWebHostBuilder(args).Build().Run();
                return 0;
            }
            catch (Exception ex)
            {
                Log.Fatal(ex, "API terminated unexpectedly");
                return 1;
            }
            finally
            {
                Log.CloseAndFlush();
            }
        }

        public static IWebHostBuilder CreateWebHostBuilder(string[] args) =>
            WebHost.CreateDefaultBuilder(args)
                .UseStartup<Startup>()
                .ConfigureServices(UseSerilog);

        // Serilog.AspNetCore 8 dropped UseSerilog() for IWebHostBuilder. This registers the same
        // services it did: route all ILogger output to the static Log.Logger configured above.
        static void UseSerilog(IServiceCollection services)
        {
            services.AddSingleton<ILoggerFactory>(_ => new SerilogLoggerFactory(logger: null, dispose: false));
            var diagnosticContext = new DiagnosticContext(logger: null);
            services.AddSingleton(diagnosticContext);
            services.AddSingleton<IDiagnosticContext>(diagnosticContext);
        }
    }
}
