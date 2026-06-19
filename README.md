# moni

Tiny Windows CLI to snapshot and switch monitor layout presets — including enabling/disabling
specific monitors when more are connected than the GPU can drive at once. It uses the Windows CCD
API (`QueryDisplayConfig`/`SetDisplayConfig`), the same one the Settings → Display page uses, so it
can switch to currently-disabled monitors that legacy tools can't see.

## Build

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and the VS
"Desktop development with C++" workload ([AOT prerequisites](https://aka.ms/nativeaot-prerequisites)).

```powershell
dotnet publish -c Release -r win-x64
# -> bin\Release\net10.0\win-x64\publish\moni.exe  (single ~2-3 MB self-contained exe)
```

Presets are saved next to `moni.exe`, so keep it somewhere writable.

## Usage

```powershell
moni snapshot work     # save the current layout as "work"
moni work              # apply "work": enable its monitors, disable all others
moni list              # show presets, the default rule, and connected monitors
moni delete work       # remove a preset

moni default set 6 work solo   # if 6 monitors connected (disabled counted) -> work, else -> solo
moni default                   # evaluate that rule and apply the chosen preset
```

Configure your displays in Settings → Display first, then `moni snapshot <name>`. Applying a preset
disables every monitor not in it, and skips (with a warning) any preset monitor that isn't connected.
