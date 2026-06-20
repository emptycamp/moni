using Moni.Application.Exceptions;
using Moni.Application.Models;
using Moni.Domain.Abstractions;
using Moni.Domain.Exceptions;
using Moni.Domain.Models;

namespace Moni.Application.Services;

public sealed class ProfileService(IDisplayService display, IProfileStore store)
{
    public Profile CreateSnapshot(string name)
    {
        ValidateName(name);

        Profile profile = display.Snapshot();
        store.SaveProfile(name, profile);

        return profile;
    }

    public ApplyResult Apply(string name)
    {
        Profile profile = LoadOrThrow(name);

        return display.Apply(profile);
    }

    public void Delete(string name)
    {
        bool deleted = store.DeleteProfile(name);

        if (!deleted)
        {
            throw new UsageException($"no profile named '{name}'");
        }
    }

    public SystemStatus GetStatus()
    {
        IReadOnlyList<string> profileNames = store.ListProfiles();
        DefaultRule? defaultRule = store.LoadDefault();

        try
        {
            IReadOnlyList<MonitorStatus> monitors = display.Status();
            return SystemStatus.WithMonitors(profileNames, defaultRule, monitors);
        }
        catch (DisplayException ex)
        {
            // A failed display query shouldn't hide the saved profiles, so report it and carry on.
            return SystemStatus.WithoutMonitors(profileNames, defaultRule, ex.Message);
        }
    }

    private Profile LoadOrThrow(string name) =>
        store.LoadProfile(name) ?? throw new UsageException($"no profile named '{name}'");

    private static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new UsageException("profile name must not be empty");
        }

        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new UsageException("profile name contains invalid characters");
        }
    }
}
