using BuildingBlocks.Hosting;
using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;
using UsersService.Data;
using UsersService.Repositories;

// UsersService (port 5301): user profiles, own database users.db.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<UsersDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Users")));
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddOutbox<UsersDbContext>();
builder.Services.AddServiceDefaults("UsersService API",
    "Microservice of user profiles. Owns users.db; publishes UserDeleted to MembershipsService.");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    UsersSeed.Initialize(scope.ServiceProvider.GetRequiredService<UsersDbContext>());
}

app.MapServiceDefaults();
app.Run();
