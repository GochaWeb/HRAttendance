using IdentityService.Domain;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Infrastructure;

// ─────────────────────────────────────────
// IdentityDbContext + EmployeeRepository in one file
// for simplicity. In larger projects you'd split them.
// ─────────────────────────────────────────
public class IdentityDbContext : DbContext
{
    public IdentityDbContext(DbContextOptions<IdentityDbContext> options) : base(options) { }

    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(200);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.Property(e => e.Department).IsRequired().HasMaxLength(100);
            entity.Property(e => e.PasswordHash).IsRequired();
            // Store enum as string — readable in DB, safe to reorder
            entity.Property(e => e.Role)
                  .HasConversion<string>()
                  .HasMaxLength(20);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
        });
    }
}

public class EmployeeRepository : IEmployeeRepository
{
    private readonly IdentityDbContext _context;

    public EmployeeRepository(IdentityDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Employee employee)
    {
        await _context.Employees.AddAsync(employee);
        await _context.SaveChangesAsync();
    }

    public async Task<Employee?> GetByIdAsync(Guid id)
        => await _context.Employees.FindAsync(id);

    // ─────────────────────────────────────────
    // Used by LoginHandler — find by email,
    // then verify the password hash
    // ─────────────────────────────────────────
    public async Task<Employee?> GetByEmailAsync(string email)
        => await _context.Employees
            .FirstOrDefaultAsync(e => e.Email == email);

    public async Task<bool> ExistsByEmailAsync(string email)
        => await _context.Employees.AnyAsync(e => e.Email == email);
}