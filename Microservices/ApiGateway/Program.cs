using ApiGateway;
using ApiGateway.Aggregates;
using BuildingBlocks.Clients;
using BuildingBlocks.Hosting;
using Microsoft.OpenApi;

// API Gateway (port 5300): the single entry point for clients.
//  * routes /api/users, /api/groups, /api/memberships to the services (YARP reverse proxy);
//  * serves aggregate endpoints /api/aggregates/* (API composition);
//  * shows one Swagger UI with the documents of all services.
var builder = WebApplication.CreateBuilder(args);

var (routes, clusters) = Routing.Build(builder.Configuration);
builder.Services.AddReverseProxy().LoadFromMemory(routes, clusters);

builder.Services.AddServiceClient<UserViewsClient>(builder.Configuration, "Users");
builder.Services.AddServiceClient<GroupViewsClient>(builder.Configuration, "Groups");
builder.Services.AddServiceClient<MembershipViewsClient>(builder.Configuration, "Memberships");
builder.Services.AddHttpClient("health", c => c.Timeout = TimeSpan.FromSeconds(2));

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DownstreamExceptionHandler>();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("gateway", new OpenApiInfo
    {
        Title = "API Gateway: aggregates",
        Version = "v1",
        Description = "Endpoints of the gateway itself that combine data of several services."
    });
    options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "ApiGateway.xml"));
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger(); // own document: /swagger/gateway/swagger.json
app.UseSwaggerUI(options =>
{
    options.DocumentTitle = "Social Network: microservices";
    options.SwaggerEndpoint("/docs/users/swagger.json", "UsersService");
    options.SwaggerEndpoint("/docs/groups/swagger.json", "GroupsService");
    options.SwaggerEndpoint("/docs/memberships/swagger.json", "MembershipsService");
    options.SwaggerEndpoint("/swagger/gateway/swagger.json", "API Gateway: aggregates");
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
app.MapControllers();
app.MapReverseProxy();
app.Run();
