using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace BuildingBlocks.Hosting;

/// <summary>What every microservice has: controllers, ProblemDetails, health check and Swagger.</summary>
public static class ServiceDefaults
{
    public static IServiceCollection AddServiceDefaults(this IServiceCollection services, string title, string description)
    {
        services.AddControllers();
        services.AddProblemDetails();
        services.AddExceptionHandler<DownstreamExceptionHandler>();
        services.AddHealthChecks();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = title, Version = "v1", Description = description });
            var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetEntryAssembly()!.GetName().Name}.xml");
            if (File.Exists(xml))
            {
                options.IncludeXmlComments(xml);
            }
        });
        return services;
    }

    public static WebApplication MapServiceDefaults(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        // The document says "server: /": opened through the gateway's Swagger UI,
        // "Try it out" sends requests to the gateway, which routes them to this service.
        app.UseSwagger(options => options.PreSerializeFilters.Add((doc, _) =>
            doc.Servers = [new OpenApiServer { Url = "/" }]));
        app.UseSwaggerUI();

        app.MapHealthChecks("/health");
        app.MapControllers();
        return app;
    }
}
