using System.Runtime.InteropServices;

namespace Moni.Infrastructure.Display.Interop;

/// <summary>
/// P/Invoke bindings to the Windows CCD (Connecting and Configuring Displays) API. Unlike the
/// legacy <c>ChangeDisplaySettingsEx</c> API it enumerates every connected target — including
/// disabled ones — which is what lets moni switch between them.
/// </summary>
internal static unsafe partial class NativeMethods
{
    public const uint QDC_ALL_PATHS = 0x00000001;
    public const uint QDC_ONLY_ACTIVE_PATHS = 0x00000002;

    public const uint SDC_APPLY = 0x00000080;
    public const uint SDC_USE_SUPPLIED_DISPLAY_CONFIG = 0x00000020;
    public const uint SDC_SAVE_TO_DATABASE = 0x00000200;
    public const uint SDC_ALLOW_CHANGES = 0x00000400;
    public const uint SDC_FORCE_MODE_ENUMERATION = 0x00001000;

    public const uint DISPLAYCONFIG_PATH_ACTIVE = 0x00000001;
    public const uint MODE_IDX_INVALID = 0xFFFFFFFF;
    public const uint MODE_INFO_TYPE_SOURCE = 1;
    public const uint MODE_INFO_TYPE_TARGET = 2;
    public const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME = 2;
    public const uint DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_PREFERRED_MODE = 3;

    public const int ERROR_SUCCESS = 0;
    public const int ERROR_INSUFFICIENT_BUFFER = 122;

    [LibraryImport("user32.dll")]
    public static partial int GetDisplayConfigBufferSizes(
        uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

    [LibraryImport("user32.dll")]
    public static partial int QueryDisplayConfig(
        uint flags,
        ref uint numPathArrayElements, DISPLAYCONFIG_PATH_INFO* pathArray,
        ref uint numModeInfoArrayElements, DISPLAYCONFIG_MODE_INFO* modeInfoArray,
        nint currentTopologyId);

    [LibraryImport("user32.dll")]
    public static partial int SetDisplayConfig(
        uint numPathArrayElements, DISPLAYCONFIG_PATH_INFO* pathArray,
        uint numModeInfoArrayElements, DISPLAYCONFIG_MODE_INFO* modeInfoArray,
        uint flags);

    [LibraryImport("user32.dll")]
    public static partial int DisplayConfigGetDeviceInfo(DISPLAYCONFIG_TARGET_DEVICE_NAME* requestPacket);

    [LibraryImport("user32.dll", EntryPoint = "DisplayConfigGetDeviceInfo")]
    public static partial int DisplayConfigGetDeviceInfo(DISPLAYCONFIG_TARGET_PREFERRED_MODE* requestPacket);
}
