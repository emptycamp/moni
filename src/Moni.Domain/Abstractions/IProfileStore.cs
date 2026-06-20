using Moni.Domain.Models;

namespace Moni.Domain.Abstractions;

public interface IProfileStore
{
    void SaveProfile(string name, Profile profile);

    Profile? LoadProfile(string name);

    bool DeleteProfile(string name);

    IReadOnlyList<string> ListProfiles();

    void SaveDefault(DefaultRule rule);

    DefaultRule? LoadDefault();

    bool DeleteDefault();
}
