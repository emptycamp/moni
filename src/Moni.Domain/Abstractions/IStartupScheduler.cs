namespace Moni.Domain.Abstractions;

/// <summary>
/// Schedules the moni executable to run once at system startup (before any user logs in), so a
/// saved default rule can be re-applied automatically after every boot.
/// </summary>
public interface IStartupScheduler
{
    /// <summary>
    /// Creates, or replaces if one already exists, the startup entry that runs
    /// <paramref name="executablePath"/> with <paramref name="arguments"/> when the computer boots.
    /// Re-running updates the single existing entry rather than adding a duplicate.
    /// </summary>
    void Register(string executablePath, string arguments);

    /// <summary>
    /// Removes the startup entry if present. Returns <see langword="true"/> when an entry existed and
    /// was removed, <see langword="false"/> when there was nothing to remove.
    /// </summary>
    bool Remove();
}
