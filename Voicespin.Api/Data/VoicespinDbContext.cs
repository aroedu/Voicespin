using Microsoft.EntityFrameworkCore;
using Voicespin.Api.Models;

namespace Voicespin.Api.Data;

public sealed class VoicespinDbContext(DbContextOptions<VoicespinDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();
    public DbSet<ProcessedEvent> ProcessedEvents => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets"); entity.HasKey(t => t.TicketId);
            entity.Property(t => t.TicketId).HasMaxLength(100);
            entity.Property(t => t.CustomerId).HasMaxLength(100);
            entity.Property(t => t.Subject).HasMaxLength(500);
            entity.Property(t => t.Status).HasConversion<string>().HasMaxLength(50);
            entity.Property(t => t.UpdatedAt).HasColumnType("datetime2(3)");
            entity.HasIndex(t => new { t.CustomerId, t.UpdatedAt }).HasDatabaseName("IX_Tickets_CustomerId_UpdatedAt");
        });
        modelBuilder.Entity<TicketEvent>(entity =>
        {
            entity.ToTable("TicketEvents"); entity.HasKey(e => e.EventId);
            entity.Property(e => e.EventId).HasMaxLength(100); entity.Property(e => e.TicketId).HasMaxLength(100);
            entity.Property(e => e.CustomerId).HasMaxLength(100); entity.Property(e => e.Type).HasConversion<string>().HasMaxLength(50);
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(50); entity.Property(e => e.Subject).HasMaxLength(500);
            entity.Property(e => e.OccurredAt).HasColumnType("datetime2(3)"); entity.Property(e => e.ReceivedAt).HasColumnType("datetime2(3)");
            entity.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.ToTable("ProcessedEvents"); entity.HasKey(e => e.EventId);
            entity.Property(e => e.EventId).HasMaxLength(100); entity.Property(e => e.ProcessedAt).HasColumnType("datetime2(3)");
            entity.HasOne(e => e.TicketEvent).WithMany().HasForeignKey(e => e.EventId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
