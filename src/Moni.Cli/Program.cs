using ConsoleAppFramework;
using Microsoft.Extensions.DependencyInjection;
using Moni.Application.Services;
using Moni.Cli;
using Moni.Domain.Abstractions;
using Moni.Infrastructure.Display;
using Moni.Infrastructure.Persistence;
using Moni.Infrastructure.Startup;

if (args.Length == 0) args = ["--help"];

var app = ConsoleApp.Create()
    .ConfigureServices(services =>
    {
        services.AddSingleton<IDisplayService, WindowsDisplayService>();
        services.AddSingleton<IStartupScheduler, WindowsStartupScheduler>();
        services.AddSingleton<IProfileStore>(_ => new JsonProfileStore(AppContext.BaseDirectory));

        services.AddSingleton<ProfileService>();
        services.AddSingleton<MonitorService>();
        services.AddSingleton<DefaultRuleService>();
    });

app.UseFilter<ExceptionFilter>();
app.Add<MoniCommands>();
app.Run(args);
