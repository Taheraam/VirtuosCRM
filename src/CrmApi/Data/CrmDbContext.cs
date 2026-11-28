using CrmApi.Models;
using Microsoft.EntityFrameworkCore;

namespace CrmApi.Data;

/// <summary>
/// Entity Framework Core database context for Accounts, Contacts, Deals, and SyncLogs.
/// Supports both SQLite (default for local dev/CI) and SQL Server via configuration.
/// </summary>
public class CrmDbContext : DbContext
{
    public CrmDbContext(DbContextOptions<CrmDbContext> options) : base(options)
    {
    }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<SyncLog> SyncLogs => Set<SyncLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Name).IsRequired().HasMaxLength(150);
            var extIndex = entity.HasIndex(a => a.ExternalId).IsUnique();
            if (Database.IsSqlServer())
            {
                extIndex.HasFilter("[ExternalId] IS NOT NULL");
            }
        });

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.ToTable("Contacts");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.FirstName).IsRequired().HasMaxLength(80);
            entity.Property(c => c.LastName).IsRequired().HasMaxLength(80);
            entity.Property(c => c.Email).IsRequired().HasMaxLength(180);
            entity.Property(c => c.Source).IsRequired().HasMaxLength(50).HasDefaultValue("Manual");

            entity.HasIndex(c => c.Email).IsUnique();
            var extIndex = entity.HasIndex(c => c.ExternalId).IsUnique();
            if (Database.IsSqlServer())
            {
                extIndex.HasFilter("[ExternalId] IS NOT NULL");
            }

            entity.HasOne(c => c.Account)
                .WithMany(a => a.Contacts)
                .HasForeignKey(c => c.AccountId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Deal>(entity =>
        {
            entity.ToTable("Deals");
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Title).IsRequired().HasMaxLength(160);
            entity.Property(d => d.Amount).HasPrecision(18, 2);
            entity.Property(d => d.Stage).IsRequired().HasMaxLength(40);

            entity.HasOne(d => d.Account)
                .WithMany(a => a.Deals)
                .HasForeignKey(d => d.AccountId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Contact)
                .WithMany(c => c.Deals)
                .HasForeignKey(d => d.ContactId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SyncLog>(entity =>
        {
            entity.ToTable("SyncLogs");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.SourceSystem).IsRequired().HasMaxLength(80);
            entity.Property(s => s.Status).IsRequired().HasMaxLength(30);
        });
    }
}
