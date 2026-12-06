namespace WoWRetailLauncher.Services;

// One safe next action for the Overview button. A verified client copy is not
// a prerequisite for preparing an owner-controlled server over pinned SSH.
// This policy has no game-version inputs and never claims gameplay readiness.
internal enum SetupDestination
{
    MyClient,
    Servers
}

internal readonly record struct SetupNextAction(
    string Title,
    string Explanation,
    string ButtonText,
    SetupDestination Destination);

internal static class SetupNextStepPolicy
{
    internal static SetupNextAction Resolve(
        bool hasVerifiedClientCopy,
        bool serverConfigured,
        bool hasSavedSshKey,
        bool sshVerifiedThisSession,
        bool serverInspected,
        bool serverSetupReviewed)
    {
        if (!serverConfigured && !hasVerifiedClientCopy)
        {
            return new(
                "Find or select your existing game",
                "Search your drives for a verified copy, or open Servers to prepare a server first. No game download is required for server setup.",
                "Open my client", SetupDestination.MyClient);
        }

        if (!serverConfigured || !hasSavedSshKey)
        {
            return new(
                "Connect your own server",
                hasVerifiedClientCopy
                    ? "Your game is preserved. Add a server and verify its SSH identity; you won't need to copy the game again."
                    : "Prepare your private server independently of a retail client. Verify its SSH identity before connecting.",
                "Configure server", SetupDestination.Servers);
        }

        if (!sshVerifiedThisSession)
        {
            return new(
                "Check your saved server connection",
                "Server settings were found. Test pinned-key SSH sign-in before inspecting or preparing the server.",
                "Test server connection", SetupDestination.Servers);
        }

        if (serverSetupReviewed)
        {
            return new(
                "Server preparation reviewed",
                "SSH and safe preparation have been saved. Gameplay is not ready until an upstream-supported client and server are independently verified.",
                "Review server readiness", SetupDestination.Servers);
        }

        if (serverInspected)
        {
            return new(
                "Continue server preparation",
                "Next: check or prepare your private server workspace. No retail client copy or playable build is required for this step.",
                "Continue setup", SetupDestination.Servers);
        }

        return new(
            "Inspect your connected server",
            "SSH works. Inspect known services and tools read-only. You can retry inspection errors without losing progress.",
            "Scan my server", SetupDestination.Servers);
    }
}
