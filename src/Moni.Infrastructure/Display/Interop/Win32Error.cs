namespace Moni.Infrastructure.Display.Interop;

internal static class Win32Error
{
    public static string Describe(string operation, int code) =>
        $"{operation} failed (Win32 error {code}: {Explain(code)})";

    private static string Explain(int code) => code switch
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
