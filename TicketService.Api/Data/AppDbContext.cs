using Microsoft.EntityFrameworkCore;

namespace TicketService.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<ProcessedEvent> Events => Set<ProcessedEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(ticket =>
        {
            ticket.HasKey(t => t.TicketId);
            ticket.Property(t => t.Status).HasConversion<string>();

            // SQLite does not keep DateTimeKind, so convert to UTC on write and mark as UTC on read.
            // Also a concurrency token: an update fails if another event changed the ticket since it was read.
            ticket.Property(t => t.UpdatedAt)
                .HasConversion(
                    value => value.ToUniversalTime(),
                    value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
                .IsConcurrencyToken();
        });

        // The primary key on EventId is what guarantees an event is processed only once.
        modelBuilder.Entity<ProcessedEvent>().HasKey(e => e.EventId);
    }
}
