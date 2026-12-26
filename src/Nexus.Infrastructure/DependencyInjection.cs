using System.Data.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Nexus.Application.Abstractions;
using Nexus.Application.Entitlements;
using Nexus.Application.Identity;
using Nexus.Application.Workspaces;
using Nexus.Infrastructure.Authentication;
using Nexus.Infrastructure.Persistence;

namespace Nexus.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Database, EF Core and the readiness check. Used by both Api and Worker.</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services)
    {
        services
            .AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                "Database:ConnectionString is required (use user-secrets or the Database__ConnectionString environment variable).")
            .ValidateOnStart();

        // Resolved lazily so configuration added by the host (or by tests) is honoured.
        services.AddSingleton<DbDataSource>(provider =>
            NpgsqlDataSource.Create(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString));

        // EF Core shares the same pooled data source as the health check.
        services.AddDbContext<NexusDbContext>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<DbDataSource>()));
        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<NexusDbContext>());
        services.AddSingleton(TimeProvider.System);

        services
            .AddHealthChecks()
            .AddCheck<PostgresHealthCheck>("postgres", tags: [HealthCheckTags.Ready]);

        return services;
    }

    /// <summary>Everything the Api needs: persistence, authentication and the use-case services.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddPersistence();
        AddAuthentication(services);

        services.AddScoped<AuthService>();
        services.AddScoped<EntitlementService>();
        services.AddScoped<WorkspaceService>();

        return services;
    }

    private static void AddAuthentication(IServiceCollection services)
    {
        services
            .AddOptions<AuthSettings>()
            .BindConfiguration(AuthSettings.SectionName)
            .Validate(
                settings => settings.IsValid(),
                "Auth settings are invalid: JwtSigningKey and TokenHashKey must be different base64 values of at least 32 bytes (use user-secrets or Auth__* environment variables).")
            .ValidateOnStart();

        services.AddSingleton(provider => provider.GetRequiredService<IOptions<AuthSettings>>().Value);
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<IOtpSender>(provider =>
            provider.GetRequiredService<IHostEnvironment>().IsDevelopment()
                ? new DevelopmentOtpSender()
                : new NotConfiguredOtpSender());

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<AuthSettings>((options, settings) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(settings.GetJwtSigningKey()),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
    }
}
