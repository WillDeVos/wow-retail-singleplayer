using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>
/// A source-only launcher decision. A receipt proves only the claimed copy build and
/// completed SHA-256 copy verification; it is NOT server authentication/protocol evidence.
/// No game/client/SSH/file operations are performed by this class.
/// </summary>
public static class RetailCompatibilityGate
{
    public const string OriginalTargetClient = "12.1.7.71240";

    public enum CopyStatus { Missing, Unverified, TargetVerified, DifferentVerifiedBuild }
    public enum NextAction { SetupServer, VerifyServerConnection, SelectClient, ReviewBlockers }

    public sealed record Assessment(
        CopyStatus Copy, NextAction Next, bool ServerPreparationAllowed,
        bool TargetCopyVerified, bool GameplayVerified, string ClientSummary,
        string CompatibilitySummary, string NextTitle, string NextExplanation,
        string NextButton);

    public static Assessment Assess(
        ClientCopyReceipt? selected, bool serverConfigured,
        bool sshVerifiedThisSession, bool serverPreparationReviewed)
    {
        var version = selected?.Version ?? "";
        var shaVerified = selected?.FullSha256Verified == true;
        var exactTarget = shaVerified && string.Equals(
            version, OriginalTargetClient, StringComparison.Ordinal);
        var copy = selected is null ? CopyStatus.Missing :
            !shaVerified ? CopyStatus.Unverified :
            exactTarget ? CopyStatus.TargetVerified : CopyStatus.DifferentVerifiedBuild;

        var clientSummary = copy switch
        {
            CopyStatus.Missing => "No preserved client copy selected.",
            CopyStatus.Unverified => "Selected client copy has not passed complete SHA-256 verification.",
            CopyStatus.TargetVerified => "Fully SHA-256 verified original target 12.1.7.71240 copy selected.",
            _ => "A verified copy is selected, but it is NOT the original target 12.1.7.71240."
        };
        var compatibility = clientSummary + " TrinityCore's pinned official source baseline is " +
            LauncherConstants.PinnedServerClientBuild +
            ", not authenticated support for 12.1.7.71240. A genuine 71240 Win/x64/WoW " +
            "auth key, exact packet opcodes, Worldserver session and MariaDB runtime are " +
            "NOT VERIFIED. Gameplay is blocked; server preparation is independent.";

        // The server preparation wizard retains its own pinned SSH and approval gates.
        // Do NOT infer game readiness from a verified SSH connection or a matched build.
        NextAction next;
        if (!serverConfigured)
            next = NextAction.SetupServer;
        else if (!sshVerifiedThisSession)
            next = NextAction.VerifyServerConnection;
        else if (!serverPreparationReviewed)
            next = NextAction.SetupServer;
        else if (!exactTarget)
            next = NextAction.SelectClient;
        else
            next = NextAction.ReviewBlockers;

        var (title, explanation, button) = next switch
        {
            NextAction.SetupServer => (
                "Prepare your private server",
                "Set up or inspect your Windows/Linux server now, even when no 71240 copy " +
                    "is selected or its version does not match the pinned TrinityCore baseline.",
                "Open server setup"),
            NextAction.VerifyServerConnection => (
                "Verify your saved private server",
                "Your previous server settings were found. Recheck the pinned SSH host " +
                    "connection before any server preparation.",
                "Verify server connection"),
            NextAction.SelectClient => (
                "Select your original 12.1.7.71240 copy",
                "Your server preparation can continue independently. Select or finish " +
                    "SHA-256 verification of the preserved original 71240 client; " +
                    "do not start or recopy the protected original.",
                "Open saved clients"),
            _ => (
                "Review compatibility blockers",
                "Server preparation and the 71240 copy are documented, but genuine " +
                    "71240 authentication, packet opcodes, Worldserver session and database " +
                    "runtime still need independent verification. Gameplay is NOT ready.",
                "Review server readiness")
        };

        return new Assessment(copy, next, true, exactTarget, false, clientSummary,
            compatibility, title, explanation, button);
    }
}