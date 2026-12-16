using Hotel.Domain.Services;

namespace Hotel.Domain.Models.Staff;

public enum UserRole { Admin, Employee }

/// <summary>
/// A back-office account. The role is the only thing that separates an administrator from an
/// employee, and deleting the last administrator is refused by the use case that has the count.
/// </summary>
public sealed class AppUser
{
    private AppUser() { }                           // EF Core

    private AppUser(string email, string fullName, string passwordHash, UserRole role)
    {
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
    }

    public int Id { get; private set; }
    public string Email { get; private set; } = "";
    public string FullName { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";
    public UserRole Role { get; private set; } = UserRole.Employee;

    public bool IsAdmin => Role == UserRole.Admin;

    public static AppUser Create(string email, string fullName, string passwordHash, UserRole role)
    {
        var normalized = EmailAddress.Normalize(email);
        if (string.IsNullOrWhiteSpace(fullName)) throw new InvalidRequest("Name is required.");
        return new AppUser(normalized, fullName.Trim(), passwordHash, role);
    }

    public override string ToString() => $"{FullName} <{Email}> ({Role})";
}
