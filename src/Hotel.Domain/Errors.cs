namespace Hotel.Domain;

/// <summary>
/// The request is malformed: a missing name, an email without an @, a stay that cannot exist.
/// It derives from ArgumentException so the screens that already catch that keep working.
/// </summary>
public class InvalidRequest(string message) : ArgumentException(message);

/// <summary>
/// The request is well formed but a rule refuses it: the room type already exists, the last
/// administrator cannot be deleted, the room is taken.
/// </summary>
public class RuleViolation(string message) : InvalidOperationException(message);
