namespace Hotel.Domain.Models.Reservations;

/// <summary>
/// The code a guest quotes at reception. Its shape is the domain's business: every code looks
/// like HB-1A2B3C4D, and nothing else is a code.
/// </summary>
public sealed class ReservationCode : IEquatable<ReservationCode>
{
    public const string Prefix = "HB-";
    private const int HexDigits = 8;

    private ReservationCode() => Value = "";        // EF Core

    private ReservationCode(string value) => Value = value;

    public string Value { get; }

    public static ReservationCode New() =>
        new(Prefix + Guid.NewGuid().ToString("N")[..HexDigits].ToUpperInvariant());

    public static ReservationCode From(string value)
    {
        var v = (value ?? "").Trim();
        if (!LooksValid(v)) throw new InvalidBookingRequest($"'{value}' is not a reservation code.");
        return new ReservationCode(v);
    }

    public static bool LooksValid(string? value) =>
        value is { Length: 11 }
        && value.StartsWith(Prefix, StringComparison.Ordinal)
        && value[Prefix.Length..].All(char.IsAsciiHexDigitUpper);

    public bool Equals(ReservationCode? other) => other is not null && Value == other.Value;
    public override bool Equals(object? obj) => Equals(obj as ReservationCode);
    public override int GetHashCode() => Value.GetHashCode(StringComparison.Ordinal);
    public override string ToString() => Value;
}
