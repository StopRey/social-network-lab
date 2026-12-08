using Yarp.ReverseProxy.Configuration;

namespace ApiGateway;

/// <summary>
/// YARP routes: the single entry point (port 5300) forwards each part of the API to the
/// service that owns it. /internal/* is not routed, so only services can send events.
/// </summary>
public static class Routing
{
    public static readonly (string Name, string Prefix)[] Services =
    [
        ("Users", "/api/users"),
        ("Groups", "/api/groups"),
        ("Memberships", "/api/memberships")
    ];

    public static (IReadOnlyList<RouteConfig> Routes, IReadOnlyList<ClusterConfig> Clusters) Build(IConfiguration configuration)
    {
        var routes = new List<RouteConfig>();
        var clusters = new List<ClusterConfig>();

        foreach (var (name, prefix) in Services)
        {
            var cluster = name.ToLowerInvariant();
            clusters.Add(new ClusterConfig
            {
                ClusterId = cluster,
                Destinations = new Dictionary<string, DestinationConfig>
                {
                    ["main"] = new() { Address = configuration[$"Services:{name}"]! }
                }
            });

            // /api/users and /api/users/... go to UsersService unchanged.
            routes.Add(new RouteConfig
            {
                RouteId = $"{cluster}-api",
                ClusterId = cluster,
                Match = new RouteMatch { Path = prefix + "/{**rest}" }
            });

            // /docs/users/swagger.json → the service's OpenAPI document, for the shared Swagger UI.
            routes.Add(new RouteConfig
            {
                RouteId = $"{cluster}-docs",
                ClusterId = cluster,
                Match = new RouteMatch { Path = $"/docs/{cluster}/swagger.json" },
                Transforms = [new Dictionary<string, string> { ["PathSet"] = "/swagger/v1/swagger.json" }]
            });
        }

        return (routes, clusters);
    }
}
