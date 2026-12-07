namespace WoWRetailLauncher.Services;

/// <summary>First-run shortcuts only choose the next local form field.
/// Never returns any credential, hostname, network command or operation.</summary>
public static class LauncherR202QuickFocusPolicy
{
    public sealed record Cue(string TargetName,string Guidance);
    public static Cue Server(string? host,string? user)
    {
        if(string.IsNullOrWhiteSpace(host))
            return new("ServerHost","Enter the private server hostname; no connection.");
        if(string.IsNullOrWhiteSpace(user))
            return new("ServerUser","Enter the server SSH account; no sign-in.");
        return new("ServerHost",
            "Review the configured server identity before explicitly signing in.");
    }
}
