using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BuildingBlocks.Messaging;

/// <summary>
/// Background worker that sends unsent outbox events to the subscribers listed in
/// configuration (Outbox:Subscribers). An event is marked sent only after every
/// subscriber accepted it; otherwise it is retried on the next pass, so a subscriber
/// that is down receives the event when it comes back (at-least-once delivery).
/// </summary>
public class OutboxDispatcher<TContext> : BackgroundService
    where TContext : DbContext, IOutboxContext
{
    public const string HttpClientName = "outbox";

    private readonly IServiceScopeFactory _scopes;
    private readonly IHttpClientFactory _http;
    private readonly ILogger<OutboxDispatcher<TContext>> _logger;
    private readonly string[] _subscribers;
    private readonly string _source;
    private readonly TimeSpan _interval;

    public OutboxDispatcher(
        IServiceScopeFactory scopes,
        IHttpClientFactory http,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<OutboxDispatcher<TContext>> logger)
    {
        _scopes = scopes;
        _http = http;
        _logger = logger;
        _subscribers = configuration.GetSection("Outbox:Subscribers").Get<string[]>() ?? [];
        _source = environment.ApplicationName;
        _interval = TimeSpan.FromSeconds(configuration.GetValue("Outbox:IntervalSeconds", 2.0));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(_interval);
        do
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Outbox pass failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DispatchPendingAsync(CancellationToken ct)
    {
        using var scope = _scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(50)
            .ToListAsync(ct);

        foreach (var message in pending)
        {
            var envelope = new EventEnvelope(message.Id, message.Type, message.OccurredAt, _source, message.Payload);
            try
            {
                foreach (var subscriber in _subscribers)
                {
                    using var response = await _http.CreateClient(HttpClientName).PostAsJsonAsync(subscriber, envelope, ct);
                    response.EnsureSuccessStatusCode();
                }

                message.ProcessedAt = DateTime.UtcNow;
                message.LastError = null;
                _logger.LogInformation("Outbox: {Type} {Id} delivered", message.Type, message.Id);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                message.Attempts++;
                message.LastError = ex.Message;
                _logger.LogWarning("Outbox: {Type} {Id} not delivered (attempt {Attempt}): {Error}",
                    message.Type, message.Id, message.Attempts, ex.Message);
            }
        }

        if (pending.Count > 0)
        {
            await db.SaveChangesAsync(ct);
        }
    }
}

public static class OutboxServiceCollectionExtensions
{
    /// <summary>Registers the outbox worker for the service's database context.</summary>
    public static IServiceCollection AddOutbox<TContext>(this IServiceCollection services)
        where TContext : DbContext, IOutboxContext
    {
        services.AddHttpClient(OutboxDispatcher<TContext>.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(5));
        services.AddHostedService<OutboxDispatcher<TContext>>();
        return services;
    }
}
