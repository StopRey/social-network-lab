using BuildingBlocks.Messaging;
using GroupsService.Models;
using Microsoft.EntityFrameworkCore;

namespace GroupsService.Data;

/// <summary>Database of GroupsService (groups.db): groups and the outbox.</summary>
public class GroupsDbContext : DbContext, IOutboxContext
{
    public GroupsDbContext(DbContextOptions<GroupsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Group> Groups => Set<Group>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Group>(e =>
        {
            e.Property(g => g.Name).HasMaxLength(100).IsRequired();
            e.Property(g => g.Description).HasMaxLength(1000).IsRequired();
            e.Property(g => g.Category).HasMaxLength(50).IsRequired();
            e.Property(g => g.City).HasMaxLength(80).IsRequired();
        });

        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("Outbox");
            e.HasIndex(m => m.ProcessedAt);
        });
    }
}
