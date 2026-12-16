using Hotel.Domain.Services;

namespace Hotel.Domain.Models.Clients;

/// <summary>
/// A front-office customer. Signing up is the only way to get one, so the email is always
/// normalized and the name is never blank.
/// </summary>
public sealed class Client
{
    private Client() { }                            // EF Core

    private Client(string email, string fullName, string phone, string passwordHash)
    {
        Email = email;
        FullName = fullName;
        Phone = phone;
        PasswordHash = passwordHash;
    }

    public int Id { get; private set; }
    public string Email { get; private set; } = "";
    public string FullName { get; private set; } = "";
    public string Phone { get; private set; } = "";
    public string PasswordHash { get; private set; } = "";

    /// <summary>The hash is made outside (it is a port); this only checks what it can check.</summary>
    public static Client Register(string email, string fullName, string phone, string passwordHash)
    {
        var normalized = EmailAddress.Normalize(email);
        if (string.IsNullOrWhiteSpace(fullName)) throw new InvalidRequest("Full name is required.");
        return new Client(normalized, fullName.Trim(), (phone ?? "").Trim(), passwordHash);
    }

    public void UpdateContact(string fullName, string phone)
    {
        if (string.IsNullOrWhiteSpace(fullName)) throw new InvalidRequest("Name is required.");
        FullName = fullName.Trim();
        Phone = (phone ?? "").Trim();
    }

    public override string ToString() => $"{FullName} <{Email}>";
}
