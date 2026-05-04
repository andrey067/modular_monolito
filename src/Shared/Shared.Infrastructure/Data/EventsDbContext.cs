using Microsoft.EntityFrameworkCore;
using Shared.Domain.Entities;

namespace Shared.Infrastructure.Data;

public class EventsDbContext : DbContext
{
    public EventsDbContext(DbContextOptions<EventsDbContext> options) : base(options)
    {
    }

    public DbSet<Event> Events => Set<Event>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Attendance> Attendances => Set<Attendance>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.ToTable("Events", "events");
            entity.HasIndex(e => e.Date);
        });

        modelBuilder.Entity<Ticket>(entity =>
        {
            entity.ToTable("Tickets", "events");
            entity.HasIndex(t => new { t.EventId, t.UserId }).IsUnique();
        });

        modelBuilder.Entity<Attendance>(entity =>
        {
            entity.ToTable("Attendances", "events");
        });
    }
}
