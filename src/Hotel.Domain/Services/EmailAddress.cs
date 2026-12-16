namespace Hotel.Domain.Services;

/// <summary>
/// An email address as this app stores it: trimmed, lower case, and with an @ in it.
/// </summary>
public static class EmailAddress
{
    public static string Normalize(string? value)
    {
        var email = (value ?? "").Trim().ToLowerInvariant();
        if (!email.Contains('@')) throw new InvalidRequest("Invalid email.");
        return email;
    }

    public static bool LooksValid(string? value) => (value ?? "").Trim().Contains('@');
}
