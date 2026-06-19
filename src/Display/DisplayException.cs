namespace Moni.Display;

/// <summary>Raised when a CCD API call fails; carries the raw Win32 code.</summary>
internal sealed class DisplayException(string operation, int code)
    : Exception($"{operation} failed (Win32 error {code}: {Explain(code)})")
{
    /// <summary>The Win32 error code returned by the failing CCD call.</summary>
    public int Code => code;

    private static string Explain(int c) => c switch
    {
        5 => "access denied",
        50 => "not supported",
        87 => "invalid parameter",
        31 => "a device attached to the system is not functioning",
        1004 => "invalid flags",
        1610 => "the configuration data is invalid",
        _ => "unexpected error",
    };
}
