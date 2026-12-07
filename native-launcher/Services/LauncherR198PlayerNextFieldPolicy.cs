namespace WoWRetailLauncher.Services;

/// <summary>Pure navigation policy. Has no SOAP, SSH, persistence, or secret output.</summary>
public static class LauncherR198PlayerNextFieldPolicy
{
    public sealed record Cue(string TargetName,string Label,string Guidance,bool Enabled);
    public static Cue Evaluate(string? adminName,bool hasAdminPassword,
        string? playerName,bool playerPasswordValid,bool busy)
    {
        if(busy)return new("","Account action in progress",
            "Wait for the current request. Nothing is submitted.",false);
        if(!LauncherPlayerReadinessPolicy.Evaluate(adminName,true,false,false,false).AdminReady)
            return new("SoapUsername","Next: SOAP administrator",
                "Focus the restricted administrator username. No connection is made.",true);
        if(!hasAdminPassword)
            return new("SoapPassword","Next: SOAP password",
                "Focus the one-time administrator password. It is not stored.",true);
        if(!System.Text.RegularExpressions.Regex.IsMatch(playerName??"",
            @"^[a-zA-Z0-9._-]{3,30}$"))
            return new("PlayerUsername","Next: player username",
                "Focus player username. No player account is created.",true);
        if(!playerPasswordValid)
            return new("PlayerPassword","Next: player password",
                "Focus player password. No account is created or reset.",true);
        return new("ListPlayerAccountsButton","Next: review account list",
            "Focus a read-only list action. Press separately to request a list.",true);
    }
}
