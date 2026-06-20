using System.Runtime.Versioning;

// This layer talks to the Windows CCD API; mark the whole assembly Windows-only so callers get the
// platform-compatibility analysis for free. The Domain and Application layers stay platform-neutral.
[assembly: SupportedOSPlatform("windows")]
