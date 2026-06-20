# moni

Tiny Windows CLI to snapshot and switch monitor layout presets — including enabling/disabling
specific monitors when more are connected than the GPU can drive at once. It uses the Windows CCD
API (`QueryDisplayConfig`/`SetDisplayConfig`), the same one the Settings → Display page uses, so it
can switch to currently-disabled monitors that legacy tools can't see.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and the VS
"Desktop development with C++" workload ([AOT prerequisites](https://aka.ms/nativeaot-prerequisites)).

```powershell
dotnet publish src/Moni.Cli/Moni.Cli.csproj -c Release -r win-x64
# -> src\Moni.Cli\bin\Release\net10.0\win-x64\publish\moni.exe  (single ~2-3 MB self-contained exe)
```

Presets are saved next to `moni.exe`, so keep it somewhere writable.

## Usage

```powershell
moni snapshot work     # save the current layout as "work"
moni work              # apply "work": enable its monitors, disable all others
moni list              # show presets, the default rule, and connected monitors (with ids)
moni delete work       # remove a preset

moni toggle 1 3 4      # flip monitors 1, 3, 4 on/off (ids from 'moni list'),
                       #   switching others off as needed to stay within 4 active

moni default count:<6 work solo   # set rule: if fewer than 6 monitors connected -> work, else solo
moni default                      # evaluate that rule and apply the chosen preset
moni default remove               # delete the default rule and its startup task

moni --help                       # auto-generated command/usage reference
```

The default rule takes `<key>:<condition> <true_profile> <false_profile>`. Only the `count` key is
supported (connected monitors, disabled included); conditions use `<`, `<=`, `>`, `>=`, `=`, `!=`.
Setting a new rule overwrites the previous one.

Setting a default rule also registers a Windows Task Scheduler entry that runs `moni default` at
system startup (no login required), so the rule is re-applied after every boot; it waits ~30 s first
to let all monitors enumerate. Re-running `moni default …` updates the same entry rather than adding
another, and `moni default remove` deletes it. Because the task runs as the SYSTEM account, these
commands need administrator rights and raise a UAC elevation prompt when you are not already elevated.

Configure your displays in Settings → Display first, then `moni snapshot <name>`. Applying a preset
disables every monitor not in it, and skips (with a warning) any preset monitor that isn't connected.

Set `MONI_DEBUG=1` to trace the underlying display calls (handy when an operation fails).

## Architecture

The solution follows a layered (onion) architecture; dependencies point inward only:

| Project | Role | Depends on |
| --- | --- | --- |
| `Moni.Domain` | Entities, value objects, domain rules, and the ports (`IDisplayService`, `IProfileStore`) | — |
| `Moni.Application` | Use-case services holding all orchestration/validation logic | Domain |
| `Moni.Infrastructure` | Adapters implementing the ports: Windows CCD API, JSON file storage | Domain |
| `Moni.Cli` | Presentation + composition root: command-line parsing, output, DI wiring | all of the above |

Commands stay thin: each parses its arguments, calls one application service, and writes the result
to the console. `Moni.Domain` and `Moni.Application` are platform-neutral; only the Windows-specific
code lives in `Moni.Infrastructure`.
