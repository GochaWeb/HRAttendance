using Microsoft.EntityFrameworkCore;
using ReportingService.Domain;

namespace ReportingService.Infrastructure;

public class ReportingDbContext : DbContext
{
    public ReportingDbContext(DbContextOptions<ReportingDbContext> options) : base(options) { }

    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AttendanceData> AttendanceData => Set<AttendanceData>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.Property(e => e.Month).IsRequired();
            entity.Property(e => e.Year).IsRequired();
            entity.Property(e => e.TotalHoursWorked).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasMaxLength(20);
            entity.Property(e => e.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<AttendanceData>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EmployeeId).IsRequired();
            entity.Property(e => e.CheckInTime).IsRequired();
            entity.Property(e => e.EventId).IsRequired().HasMaxLength(100);

            // Unique index on EventId — enforces idempotency at DB level
            entity.HasIndex(e => e.EventId).IsUnique();
        });
    }
}