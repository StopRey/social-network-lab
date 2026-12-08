using BuildingBlocks.Clients;
using BuildingBlocks.Hosting;
using BuildingBlocks.Messaging;
using GroupsService.Data;
using GroupsService.Repositories;
using Microsoft.EntityFrameworkCore;

// GroupsService (port 5302): groups, own database groups.db.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<GroupsDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Groups")));
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddServiceClient<UsersClient>(builder.Configuration, "Users");
builder.Services.AddOutbox<GroupsDbContext>();
builder.Services.AddServiceDefaults("GroupsService API",
    "Microservice of groups. Owns groups.db; checks founders in UsersService; "
    + "publishes GroupCreated and GroupDeleted to MembershipsService.");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    GroupsSeed.Initialize(scope.ServiceProvider.GetRequiredService<GroupsDbContext>());
}

app.MapServiceDefaults();
app.Run();
