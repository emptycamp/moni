namespace Moni.Cli;

/// <summary>Process exit codes.</summary>
internal static class ExitCode
{
    public const int Success = 0;
    public const int Usage = 1;   // bad arguments / not found
    public const int Error = 2;   // operation failed
}
