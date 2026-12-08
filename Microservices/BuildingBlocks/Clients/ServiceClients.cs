using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace BuildingBlocks.Clients;

/// <summary>What other services need to know about a user (the rest stays in UsersService).</summary>
public record UserSummary(int Id, string FullName, string Email);

/// <summary>What other services need to know about a group.</summary>
public record GroupSummary(int Id, string Name, string Category, bool IsPrivate);

/// <summary>The called service did not answer (down, timeout, 5xx): the caller returns 503.</summary>
public class DownstreamUnavailableException(string service, Exception? inner = null)
    : Exception($"{service} is unavailable.", inner)
{
    public string Service { get; } = service;
}

/// <summary>Base of the typed HTTP clients: GET one by id (404 → null) and GET many by ?ids=.</summary>
public abstract class ServiceClient<TSummary>
    where TSummary : class
{
    protected readonly HttpClient Http;
    private readonly string _service;
    private readonly string _path;

    protected ServiceClient(HttpClient http, string service, string path)
    {
        Http = http;
        _service = service;
        _path = path;
    }

    /// <summary>GET of the whole list (used by the gateway).</summary>
    public async Task<List<TSummary>> GetAllAsync(CancellationToken ct = default)
    {
        try
        {
            return await Http.GetFromJsonAsync<List<TSummary>>(_path, ct) ?? [];
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            throw new DownstreamUnavailableException(_service, ex);
        }
    }

    public async Task<TSummary?> GetAsync(int id, CancellationToken ct = default)
    {
        try
        {
            using var response = await Http.GetAsync($"{_path}/{id}", ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<TSummary>(ct);
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            throw new DownstreamUnavailableException(_service, ex);
        }
    }

    // Network errors, timeouts (incl. Polly's TimeoutRejectedException), 5xx after retries
    // and an open circuit breaker (BrokenCircuitException) all mean "the service is unavailable".
    private static bool IsUnavailable(Exception ex)
        => ex is HttpRequestException or TaskCanceledException or TimeoutException
            || ex.GetType().Name is "TimeoutRejectedException" or "BrokenCircuitException";

    public async Task<Dictionary<int, TSummary>> GetManyAsync(IEnumerable<int> ids, Func<TSummary, int> key, CancellationToken ct = default)
    {
        var list = ids.Distinct().ToList();
        if (list.Count == 0)
        {
            return [];
        }

        try
        {
            var items = await Http.GetFromJsonAsync<List<TSummary>>($"{_path}?ids={string.Join(',', list)}", ct) ?? [];
            return items.ToDictionary(key);
        }
        catch (Exception ex) when (IsUnavailable(ex))
        {
            throw new DownstreamUnavailableException(_service, ex);
        }
    }
}

/// <summary>Typed client of UsersService.</summary>
public class UsersClient(HttpClient http) : ServiceClient<UserSummary>(http, "UsersService", "api/users")
{
    public Task<Dictionary<int, UserSummary>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default)
        => GetManyAsync(ids, u => u.Id, ct);
}

/// <summary>Typed client of GroupsService.</summary>
public class GroupsClient(HttpClient http) : ServiceClient<GroupSummary>(http, "GroupsService", "api/groups")
{
    public Task<Dictionary<int, GroupSummary>> GetManyAsync(IEnumerable<int> ids, CancellationToken ct = default)
        => GetManyAsync(ids, g => g.Id, ct);
}

public static class ServiceClientExtensions
{
    /// <summary>
    /// Registers a typed client whose address comes from configuration (Services:Users, ...)
    /// with the standard resilience pipeline: timeouts, retries with backoff and a circuit breaker.
    /// </summary>
    public static IServiceCollection AddServiceClient<TClient>(this IServiceCollection services, IConfiguration configuration, string name)
        where TClient : class
    {
        var address = configuration[$"Services:{name}"]
            ?? throw new InvalidOperationException($"Services:{name} is not configured.");
        services.AddHttpClient<TClient>(c => c.BaseAddress = new Uri(address.TrimEnd('/') + "/"))
            .AddStandardResilienceHandler(o =>
            {
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
                o.Retry.MaxRetryAttempts = 2;
            });
        return services;
    }
}
