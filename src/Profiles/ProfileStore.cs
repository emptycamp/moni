using System.Text.Json;
using Moni.Models;

namespace Moni.Profiles;

/// <summary>
/// <see cref="IProfileStore"/> backed by JSON files in one directory (the executable's folder).
/// Profiles are stored as <c>&lt;name&gt;.moni.json</c>; the rule as a fixed hidden file.
/// </summary>
internal sealed class ProfileStore : IProfileStore
{
    private const string ProfileExt = ".moni.json";
    private const string DefaultsFile = ".moni-defaults.json";

    private readonly string _directory;

    public ProfileStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        _directory = directory;
    }

    /// <inheritdoc />
    public void SaveProfile(string name, Profile profile) =>
        File.WriteAllText(ProfilePath(name), JsonSerializer.Serialize(profile, JsonContext.Default.Profile));

    /// <inheritdoc />
    public Profile? LoadProfile(string name)
    {
        var path = ProfilePath(name);
        return File.Exists(path)
            ? JsonSerializer.Deserialize(File.ReadAllText(path), JsonContext.Default.Profile)
            : null;
    }

    /// <inheritdoc />
    public bool DeleteProfile(string name)
    {
        var path = ProfilePath(name);
        if (!File.Exists(path)) return false;
        File.Delete(path);
        return true;
    }

    /// <inheritdoc />
    public IReadOnlyList<string> ListProfiles() =>
        [.. Directory.EnumerateFiles(_directory, "*" + ProfileExt)
            .Select(f => Path.GetFileName(f)[..^ProfileExt.Length])
            .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)];

    /// <inheritdoc />
    public void SaveDefault(DefaultRule rule) =>
        File.WriteAllText(DefaultsPath, JsonSerializer.Serialize(rule, JsonContext.Default.DefaultRule));

    /// <inheritdoc />
    public DefaultRule? LoadDefault() =>
        File.Exists(DefaultsPath)
            ? JsonSerializer.Deserialize(File.ReadAllText(DefaultsPath), JsonContext.Default.DefaultRule)
            : null;

    private string ProfilePath(string name) => Path.Combine(_directory, name + ProfileExt);
    private string DefaultsPath => Path.Combine(_directory, DefaultsFile);
}
