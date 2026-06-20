using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.Versioning;
using System.Security.Principal;
using Moni.Domain.Abstractions;

namespace Moni.Infrastructure.Startup;

/// <summary>
/// Registers a boot-time entry with the Windows Task Scheduler (via <c>schtasks.exe</c>) so moni runs
/// once at system startup, before any user logs in. The task runs as the SYSTEM account, so creating
/// or deleting it needs administrator rights; when the current process is not elevated the operation
/// is performed through a UAC prompt rather than failing.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsStartupScheduler : IStartupScheduler
{
    // A fixed task name so re-registering overwrites the one entry instead of creating duplicates.
    private const string TaskName = "Moni Default";

    // Displays can take a moment to enumerate after boot; wait (mmmm:ss) before counting them so the
    // rule evaluates against the final set of monitors rather than a half-initialised one.
    private const string BootDelay = "0000:30";

    // schtasks' exit code when the user dismisses the UAC prompt (ERROR_CANCELLED).
    private const int ErrorCancelled = 1223;

    public void Register(string executablePath, string arguments)
    {
        // Quote the path so a location with spaces (e.g. 'Program Files') survives Task Scheduler's
        // own parsing of the run command; the remainder is passed to moni as its arguments.
        string runCommand = $"\"{executablePath}\" {arguments}".TrimEnd();
        string[] command =
        [
            "/Create", "/TN", TaskName, "/TR", runCommand,
            "/SC", "ONSTART", "/RU", "SYSTEM", "/RL", "HIGHEST", "/DELAY", BootDelay, "/F",
        ];

        if (IsElevated())
        {
            (int exitCode, string error) = RunDirect(command);
            if (exitCode != 0)
            {
                throw Failed(error, exitCode);
            }
        }
        else if (RunElevated(command) != 0)
        {
            throw new InvalidOperationException("the startup task could not be created.");
        }
    }

    public bool Remove()
    {
        if (IsElevated())
        {
            // Already elevated: query and delete directly so the outcome can be reported precisely.
            if (RunDirect("/Query", "/TN", TaskName).ExitCode != 0)
            {
                return false;
            }

            (int exitCode, string error) = RunDirect("/Delete", "/TN", TaskName, "/F");
            if (exitCode != 0)
            {
                throw Failed(error, exitCode);
            }

            return true;
        }

        // Not elevated: a plain query cannot see a SYSTEM task, so elevate the delete (raising the UAC
        // prompt) and infer from its result whether a task was there — once elevated, a non-zero exit
        // means there was nothing to delete.
        return RunElevated("/Delete", "/TN", TaskName, "/F") == 0;
    }

    private static bool IsElevated()
    {
        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static InvalidOperationException Failed(string error, int exitCode) =>
        new(error.Length > 0 ? $"schtasks failed: {error}" : $"schtasks exited with code {exitCode}");

    private static (int ExitCode, string Error) RunDirect(params string[] arguments)
    {
        var startInfo = new ProcessStartInfo("schtasks.exe")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        AddArguments(startInfo, arguments);

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException("could not start schtasks.exe");

        // schtasks' output is small and bounded, so draining stdout before stderr cannot deadlock.
        process.StandardOutput.ReadToEnd();
        string error = process.StandardError.ReadToEnd().Trim();
        process.WaitForExit();

        return (process.ExitCode, error);
    }

    private static int RunElevated(params string[] arguments)
    {
        // 'runas' raises the UAC prompt, which requires ShellExecute; the window is hidden so the
        // brief schtasks console does not flash on screen.
        var startInfo = new ProcessStartInfo("schtasks.exe")
        {
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden,
        };
        AddArguments(startInfo, arguments);

        try
        {
            using Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("could not start schtasks.exe");
            process.WaitForExit();
            return process.ExitCode;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            throw new InvalidOperationException("elevation was declined, so the startup task was not changed.");
        }
    }

    private static void AddArguments(ProcessStartInfo startInfo, string[] arguments)
    {
        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }
    }
}
