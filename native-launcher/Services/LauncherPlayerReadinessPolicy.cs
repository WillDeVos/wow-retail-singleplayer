using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only account-form guidance. Never connects, stores, or echoes passwords.
/// The actual PlayerAccounts SOAP/SSH validation remains authoritative.
/// </summary>
public static class LauncherPlayerReadinessPolicy
{
    private static readonly Regex AdminName = new(
        @"^[a-zA-Z0-9._-]{2,64}$", RegexOptions.Compiled);

    public sealed record Review(
        bool AdminReady, bool PlayerReady, bool CanList, bool CanMutate,
        string AdminGuidance, string PlayerGuidance, string TransportGuidance);

    public static Review Evaluate(string? adminUsername, bool hasAdminPassword,
        bool playerCredentialsValid, bool remoteSelected, bool busy)
    {
        var adminValid=AdminName.IsMatch(adminUsername??"");
        var adminReady=adminValid && hasAdminPassword;
        return new(
            adminReady,playerCredentialsValid,
            adminReady && !busy,adminReady && playerCredentialsValid && !busy,
            busy ? "An account request is in progress. Repeated taps are disabled."
            : !adminValid ? "Step 1: enter a restricted SOAP administrator username (2–64 safe characters)."
            : !hasAdminPassword ? "Step 1: enter the SOAP administrator password. It will not be saved."
            : "Step 1 complete: credentials entered, not yet authenticated by the server.",
            busy ? "Wait for the current operation to finish."
            : !playerCredentialsValid
                ? "Step 2: player username 3–30 safe characters; password 8–64 allowed characters."
                : "Step 2 complete: player fields satisfy local format checks.",
            remoteSelected
                ? "Remote mode: verified SSH identity and tunnel will be checked when the request runs. No connection has been made."
                : "Local mode: restricted SOAP endpoint is 127.0.0.1:7878. No connection has been made.");
    }
}
