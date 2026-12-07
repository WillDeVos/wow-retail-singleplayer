namespace WoWRetailLauncher.Services;

/// <summary>Read-only, nonsecret first-run task guidance. No network activity.</summary>
public static class LauncherR201FirstRunTaskGuidance
{
    public sealed record Review(string Summary,string ServerButton,string PlayerButton,
        string ServerNextStep,string PlayerNextStep,bool SafeToReviewServer,bool SafeToReviewPlayers);
    public static Review Evaluate(string? serverHost,string? serverUser,
        bool sshSessionVerified,bool remoteAccounts,
        bool adminUserPresent,bool adminPasswordPresent,
        bool playerNamePresent,bool playerPasswordValid,bool playerActionBusy)
    {
        var host=!string.IsNullOrWhiteSpace(serverHost);
        var user=!string.IsNullOrWhiteSpace(serverUser);
        var server=!host
            ?"Step 1: enter your private server hostname or IP. No connection is attempted."
            :!user
                ?"Step 1: enter the server account username; check its host key before sign-in."
                :!sshSessionVerified
                    ?"Step 1: review server details, independently verify its SSH identity and explicitly sign in."
                    :"Server SSH was verified in this session. Live server configuration still needs separate approval.";
        var player=playerActionBusy
            ?"Player administration is busy. No other player action is permitted."
            :remoteAccounts&&!sshSessionVerified
                ?"Step 2: remote player administration needs verified SSH first. No SOAP request was sent."
                :!adminUserPresent
                    ?"Step 2: enter the restricted SOAP administrator username; not your Battle.net account."
                    :!adminPasswordPresent
                        ?"Step 2: enter the SOAP administrator password. It will not be saved."
                        :!playerNamePresent
                            ?"Step 2: enter the player's account username."
                            :!playerPasswordValid
                                ?"Step 2: enter a valid player password; no account command has been executed."
                                :"Player fields are ready for a separately approved account action; no SOAP request has run.";
        return new("Start with Server setup, then Players. This launcher does not prove original retail client compatibility or automatically change your server.",
            host?"Review server setup":"Set up private server",
            "Review player accounts",server,player,true,!playerActionBusy);
    }
}
