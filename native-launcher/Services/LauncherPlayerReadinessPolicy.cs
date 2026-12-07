using System.Text.RegularExpressions;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Read-only account-form guidance. Never connects, stores, or echoes passwords.
/// Mutations require a recent successful read-only listing for the same selected
/// server and administrator name, then retain their separate Yes/No approval.
/// </summary>
public static class LauncherPlayerReadinessPolicy
{
    private static readonly Regex AdminName = new(
        @"^[a-zA-Z0-9._-]{2,64}$", RegexOptions.Compiled);
    public static readonly TimeSpan ReadOnlyListLifetime=TimeSpan.FromMinutes(2);

    public sealed record Review(
        bool AdminReady, bool PlayerReady, bool CanList, bool CanMutate,
        bool ReadOnlyListCurrent,
        string AdminGuidance, string PlayerGuidance, string TransportGuidance);

    public static bool IsReadOnlyListFresh(bool listingSucceeded,
        DateTimeOffset listedAt,DateTimeOffset now)
    {
        if(!listingSucceeded || now<listedAt)return false;
        return now-listedAt<=ReadOnlyListLifetime;
    }

    public static string? ReadOnlyListExpiryGuidance(DateTimeOffset? listedAt,
        DateTimeOffset now)
    {
        if(listedAt is not {} stamp || !IsReadOnlyListFresh(true,stamp,now))
            return null;
        var secondsRemaining=Math.Max(0,(int)Math.Ceiling(
            (ReadOnlyListLifetime-(now-stamp)).TotalSeconds));
        return $"Read-only review expires in {secondsRemaining/60}:{secondsRemaining%60:D2}.";
    }

    public static Review Evaluate(string? adminUsername, bool hasAdminPassword,
        bool playerCredentialsValid, bool remoteSelected, bool busy,
        bool readOnlyListCurrent=false)
    {
        var adminValid=AdminName.IsMatch(adminUsername??"");
        var adminReady=adminValid && hasAdminPassword;
        return new(
            adminReady,playerCredentialsValid,
            adminReady && !busy,
            adminReady && playerCredentialsValid && readOnlyListCurrent && !busy,
            readOnlyListCurrent,
            busy ? "An account request is in progress. Repeated taps are disabled."
            : !adminValid ? "Step 1: enter a restricted SOAP administrator username (2–64 safe characters)."
            : !hasAdminPassword ? "Step 1: enter the SOAP administrator password. It will not be saved."
            : "Step 1 complete: credentials entered, not yet authenticated by the server.",
            busy ? "Wait for the current operation to finish."
            : !playerCredentialsValid
                ? "Step 2: player username 3–30 safe characters; password 8–64 allowed characters."
                : !readOnlyListCurrent
                    ? "Step 2 complete: player fields pass local checks. Step 3: list accounts (read-only) before creating or resetting."
                    : "Step 2 complete: player fields pass local checks. The current read-only account list is confirmed.",
            remoteSelected
                ? readOnlyListCurrent
                    ? "Remote mode: the read-only list succeeded for this selected host. Each change still uses verified SSH and its own Yes/No approval."
                    : "Remote mode: verified SSH identity and tunnel will be checked when listing runs. List accounts first. No connection has been made."
                : readOnlyListCurrent
                    ? "Local mode: the read-only list succeeded from 127.0.0.1:7878. Each change still requires its own Yes/No approval."
                    : "Local mode: restricted SOAP endpoint is 127.0.0.1:7878. List accounts first; no connection has been made.");
    }
}
