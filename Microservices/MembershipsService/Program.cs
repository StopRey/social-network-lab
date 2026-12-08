using BuildingBlocks.Clients;
using BuildingBlocks.Hosting;
using MembershipsService.Data;
using MembershipsService.Events;
using MembershipsService.Repositories;
using Microsoft.EntityFrameworkCore;

// MembershipsService (port 5303): User–Group memberships, own database memberships.db.
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<MembershipsDbContext>(o => o.UseSqlite(builder.Configuration.GetConnectionString("Memberships")));
builder.Services.AddScoped<IMembershipRepository, MembershipRepository>();
builder.Services.AddScoped<MembershipEventHandler>();
builder.Services.AddServiceClient<UsersClient>(builder.Configuration, "Users");
builder.Services.AddServiceClient<GroupsClient>(builder.Configuration, "Groups");
builder.Services.AddServiceDefaults("MembershipsService API",
    "Microservice of the User–Group link. Owns memberships.db; checks users and groups in their services; "
    + "receives UserDeleted, GroupCreated and GroupDeleted events.");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    MembershipsSeed.Initialize(scope.ServiceProvider.GetRequiredService<MembershipsDbContext>());
}

app.MapServiceDefaults();
app.Run();
