using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using RabbitMQ.Client;
using Shared.Messaging;

namespace OnlineStore.Web.Services;

// Health checks answer one question: "is this app and what it depends on working right now?"
// They are exposed at /health so a person, a script or Docker can ask without logging in.

// Can the app open its SQL Server database?
public class DbContextHealthCheck<TContext> : IHealthCheck where TContext : DbContext
{
    private readonly TContext _context;

    public DbContextHealthCheck(TContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _context.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("Database reachable.")
                : HealthCheckResult.Unhealthy("Cannot connect to the database.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database check failed.", ex);
        }
    }
}

// Can the app open a connection to RabbitMQ? Skipped when the app runs without messaging.
public class RabbitMqHealthCheck : IHealthCheck
{
    private readonly RabbitMqSettings _settings;
    private readonly IConfiguration _configuration;

    public RabbitMqHealthCheck(RabbitMqSettings settings, IConfiguration configuration)
    {
        _settings = settings;
        _configuration = configuration;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        if (_configuration["Integration:Transport"] != "RabbitMq")
        {
            return HealthCheckResult.Healthy("Messaging is switched off (OutboxOnly mode).");
        }

        try
        {
            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost
            };

            // Do not let a dead broker hold the health page for long.
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));

            await using var connection = await factory.CreateConnectionAsync(timeout.Token);

            return HealthCheckResult.Healthy("Connected to RabbitMQ.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Cannot reach RabbitMQ.", ex);
        }
    }
}

// Writes the result as small JSON: overall status plus one line per check.
public static class HealthResponse
{
    public static Task WriteAsync(HttpContext httpContext, HealthReport report)
    {
        httpContext.Response.ContentType = "application/json";

        var body = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.ToDictionary(
                e => e.Key,
                e => new { status = e.Value.Status.ToString(), detail = e.Value.Description })
        };

        return httpContext.Response.WriteAsync(JsonSerializer.Serialize(body));
    }
}
