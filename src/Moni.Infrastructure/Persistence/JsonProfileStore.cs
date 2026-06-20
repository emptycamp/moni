using System.Text.Json;
using Moni.Domain.Abstractions;
using Moni.Domain.Models;

namespace Moni.Infrastructure.Persistence;

public sealed class JsonProfileStore : IProfileStore
{
    private const string ProfileFileExtension = ".moni.json";
    private const string DefaultRuleFileName = ".moni-defaults.json";

    private readonly string _directory;

    public JsonProfileStore(string directory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);

        _directory = directory;
    }

    public void SaveProfile(string name, Profile profile)
    {
        string path = GetProfilePath(name);
        string json = JsonSerializer.Serialize(profile, ProfileJsonContext.Default.Profile);

        File.WriteAllText(path, json);
    }

    public Profile? LoadProfile(string name)
    {
        string path = GetProfilePath(name);

        if (!File.Exists(path))
        {
            return null;
        }

        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize(json, ProfileJsonContext.Default.Profile);
    }

    public bool DeleteProfile(string name)
    {
        string path = GetProfilePath(name);

        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    public IReadOnlyList<string> ListProfiles()
    {
        IEnumerable<string> profileFiles = Directory.EnumerateFiles(_directory, "*" + ProfileFileExtension);

        return [.. profileFiles
            .Select(GetProfileNameFromPath)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)];
    }

    public void SaveDefault(DefaultRule rule)
    {
        string path = GetDefaultRulePath();
        string json = JsonSerializer.Serialize(rule, ProfileJsonContext.Default.DefaultRule);

        File.WriteAllText(path, json);
    }

    public DefaultRule? LoadDefault()
    {
        string path = GetDefaultRulePath();

        if (!File.Exists(path))
        {
            return null;
        }

        string json = File.ReadAllText(path);
        return JsonSerializer.Deserialize(json, ProfileJsonContext.Default.DefaultRule);
    }

    public bool DeleteDefault()
    {
        string path = GetDefaultRulePath();

        if (!File.Exists(path))
        {
            return false;
        }

        File.Delete(path);
        return true;
    }

    private string GetProfilePath(string name) => Path.Combine(_directory, name + ProfileFileExtension);

    private string GetDefaultRulePath() => Path.Combine(_directory, DefaultRuleFileName);

    private static string GetProfileNameFromPath(string filePath)
    {
        string fileName = Path.GetFileName(filePath);

        return fileName[..^ProfileFileExtension.Length];
    }
}
