using BuildingBlocks.Messaging;
using MembershipsService.Models;
using Microsoft.EntityFrameworkCore;

namespace MembershipsService.Data;

/// <summary>Database of MembershipsService (memberships.db): memberships and the inbox of handled events.</summary>
public class MembershipsDbContext : DbContext
{
    public MembershipsDbContext(DbContextOptions<MembershipsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Membership>(e =>
        {
            e.HasKey(m => new { m.UserId, m.GroupId });
            e.HasIndex(m => m.GroupId);
            e.Property(m => m.Role).HasMaxLength(30).IsRequired();
            e.Property(m => m.Note).HasMaxLength(200);
        });

        modelBuilder.Entity<ProcessedEvent>(e => e.ToTable("Inbox"));
    }
}
