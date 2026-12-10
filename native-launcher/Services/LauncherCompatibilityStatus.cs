namespace WoWRetailLauncher.Services;

/// <summary>
/// Describes whether TrinityCore has officially verified this pairing. Build
/// number equality alone is never treated as client compatibility.
/// </summary>
internal static class LauncherCompatibilityStatus
{
    internal static string Describe(string? clientBuild,string serverBuild)
    {
        var client=Display(clientBuild);
        var server=Display(serverBuild);
        var observed=client is null
            ? "No verified client build is selected."
            : $"Observed client build {client} and TrinityCore server build {server}.";
        return "⚠ Client/server version unsupported — this project has no upstream-verified supported pairing. "
            +observed+" Safe server preparation remains available; gameplay is not verified.";
    }

    private static string? Display(string? value)
    {
        if(string.IsNullOrWhiteSpace(value))return null;
        var safe=new string(value.Where(c=>char.IsAsciiLetterOrDigit(c)||c is '.' or '-')
            .Take(40).ToArray());
        return string.IsNullOrWhiteSpace(safe)?null:safe;
    }
}
