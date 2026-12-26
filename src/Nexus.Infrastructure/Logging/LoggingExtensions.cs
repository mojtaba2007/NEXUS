using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace Nexus.Infrastructure.Logging;

public static class LoggingExtensions
{
    /// <summary>
    /// Structured logging. Development: readable console. Elsewhere: one compact JSON object per line.
    /// SQL text is logged only at Warning and above, and secrets must never be passed to loggers.
    /// </summary>
    public static IServiceCollection AddNexusLogging(
        this IServiceCollection services, IHostEnvironment environment, string applicationName)
    {
        services.AddSerilog((_, logger) =>
        {
            logger
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", applicationName)
                .Enrich.WithProperty("Environment", environment.EnvironmentName);

            if (environment.IsDevelopment())
            {
                logger.WriteTo.Console(
                    outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}");
            }
            else
            {
                logger.WriteTo.Console(new CompactJsonFormatter());
            }
        });

        return services;
    }
}
