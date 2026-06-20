namespace Moni.Application.Exceptions;

/// <summary>
/// A user-facing usage error (bad arguments, an unknown name, a violated constraint) — distinct from
/// an unexpected operation failure, so callers can report the two differently.
/// </summary>
public sealed class UsageException(string message) : Exception(message);
