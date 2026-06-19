using ConsoleAppFramework;
using Moni.Cli;
using Moni.Display;
using Moni.Profiles;

IDisplayService display = new DisplayService();
IProfileStore store = new ProfileStore(AppContext.BaseDirectory);
ConsoleApp.ServiceProvider = new MoniServiceProvider(display, store);

if (args.Length == 0) args = ["--help"];

var app = ConsoleApp.Create();
app.Add<MoniCommands>();
app.Run(args);

/// <summary>Resolves the dependencies ConsoleAppFramework needs to construct command classes.</summary>
file sealed class MoniServiceProvider(IDisplayService display, IProfileStore store) : IServiceProvider
{
    public object? GetService(Type type) =>
        type == typeof(IDisplayService) ? display :
        type == typeof(IProfileStore) ? store :
        null;
}
