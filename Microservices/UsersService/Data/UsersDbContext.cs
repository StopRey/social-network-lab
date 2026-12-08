using BuildingBlocks.Messaging;
using Microsoft.EntityFrameworkCore;
using UsersService.Models;

namespace UsersService.Data;

/// <summary>Database of UsersService (users.db): profiles and the outbox. No other service reads it.</summary>
public class UsersDbContext : DbContext, IOutboxContext
{
    public UsersDbContext(DbContextOptions<UsersDbContext> options)
        : base(options)
    {
    }

    public DbSet<UserProfile> Users => Set<UserProfile>();

    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<UserProfile>(e =>
        {
            e.ToTable("Users");
            e.Property(u => u.FirstName).HasMaxLength(50).IsRequired();
            e.Property(u => u.LastName).HasMaxLength(50).IsRequired();
            e.Property(u => u.Email).HasMaxLength(100).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.City).HasMaxLength(80).IsRequired();
            e.Property(u => u.Bio).HasMaxLength(500);
            e.Ignore(u => u.FullName);
        });

        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.ToTable("Outbox");
            e.HasIndex(m => m.ProcessedAt);
        });
    }
}
