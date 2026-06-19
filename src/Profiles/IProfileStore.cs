using Moni.Models;

namespace Moni.Profiles;

/// <summary>Persists profiles and the default rule as JSON files next to the executable.</summary>
internal interface IProfileStore
{
    void SaveProfile(string name, Profile profile);

    /// <summary>Loads a profile, or <c>null</c> if none with that name exists.</summary>
    Profile? LoadProfile(string name);

    /// <summary>Deletes a profile; returns <c>false</c> if it did not exist.</summary>
    bool DeleteProfile(string name);

    IReadOnlyList<string> ListProfiles();

    void SaveDefault(DefaultRule rule);

    /// <summary>Loads the default rule, or <c>null</c> if none has been set.</summary>
    DefaultRule? LoadDefault();
}
