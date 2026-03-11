namespace IdentityService.Domain;

public enum EmployeeRole
{
    Employee,
    Manager,
    Admin
}

public class Employee
{
    public Guid Id { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string Department { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;
    public EmployeeRole Role { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public bool IsActive { get; private set; }

    private Employee() { }

    public static Employee Create(
        string fullName,
        string email,
        string department,
        string plainPassword,
        EmployeeRole role = EmployeeRole.Employee)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.");
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.");
        if (string.IsNullOrWhiteSpace(department))
            throw new ArgumentException("Department is required.");
        if (string.IsNullOrWhiteSpace(plainPassword))
            throw new ArgumentException("Password is required.");

        return new Employee
        {
            Id           = Guid.NewGuid(),
            FullName     = fullName,
            Email        = email,
            Department   = department,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(plainPassword),
            Role         = role,
            CreatedAt    = DateTime.UtcNow,
            IsActive     = true
        };
    }

    public bool VerifyPassword(string plainPassword)
        => BCrypt.Net.BCrypt.Verify(plainPassword, PasswordHash);

    public void Deactivate()
    {
        if (!IsActive)
            throw new InvalidOperationException("Employee is already inactive.");
        IsActive = false;
    }

    public void UpdateDepartment(string newDepartment)
    {
        if (string.IsNullOrWhiteSpace(newDepartment))
            throw new ArgumentException("Department cannot be empty.");
        Department = newDepartment;
    }
}