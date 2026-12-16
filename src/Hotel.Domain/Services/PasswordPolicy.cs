namespace Hotel.Domain.Services;

/// <summary>
/// The password rule, in one place, because the client sign-up and the staff form both need it.
/// The hash itself is not the domain's business; that is a port.
/// </summary>
public static class PasswordPolicy
{
    public const int MinimumLength = 8;

    public static void EnsureAcceptable(string? password)
    {
        if ((password ?? "").Length < MinimumLength)
            throw new InvalidRequest($"Password must have at least {MinimumLength} characters.");
    }
}
