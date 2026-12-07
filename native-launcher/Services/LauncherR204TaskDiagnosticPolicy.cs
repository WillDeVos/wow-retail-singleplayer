namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only first-run progress and next *focus* target. Uses only Boolean
/// completeness and session-local SSH status. Never echoes hostnames,
/// usernames, passwords, fingerprints or stored settings.
/// </summary>
public static class LauncherR204TaskDiagnosticPolicy
{
    public sealed record Review(
        string Summary,string ServerStatus,string PlayerStatus,
        bool PreferServerReview,string? NextFocusTarget);

    public static Review Evaluate(
        bool serverHostEntered,bool serverUsernameEntered,
        bool sshVerifiedThisSession,bool remotePlayerMode,
        bool administratorFieldsValid,bool playerFieldsValid,bool playerBusy)
    {
        var server=!serverHostEntered?"hostname needed":
            !serverUsernameEntered?"server username needed":
            !sshVerifiedThisSession?"SSH not verified this session":
            "SSH verified this session";

        var remoteFirst=remotePlayerMode&&!sshVerifiedThisSession&&!playerBusy;
        var player=playerBusy?"request in progress":
            remotePlayerMode&&!sshVerifiedThisSession?"verify server SSH before remote request":
            !administratorFieldsValid?"administrator fields incomplete":
            !playerFieldsValid?"player fields incomplete":
            "inputs checked locally; no account request sent";
        return new(
            "Server setup: "+server+" | Players: "+player+
            ". Status only; not a game-login or compatibility test.",
            server,player,remoteFirst,
            playerBusy?null:remoteFirst?"PlayerReviewServer":null);
    }
}
