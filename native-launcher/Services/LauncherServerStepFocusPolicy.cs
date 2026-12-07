namespace WoWRetailLauncher.Services;

/// <summary>
/// Maps the current original WPF server wizard state to a navigation target.
/// This policy never advances a wizard, asserts SSH verification or executes
/// any network, service, staging or account operation.
/// </summary>
public static class LauncherServerStepFocusPolicy
{
    public sealed record Cue(string TargetName,string ButtonLabel,string Guidance);

    public static Cue Evaluate(int step,bool fingerprint,bool advanced)
    {
        if(step<0 || step>5)
            throw new ArgumentOutOfRangeException(nameof(step));
        if(advanced)
            return new("ServerService","Focus service selection",
                "Optional service controls: focus the service selector. Status and changes require their own approval.");
        if(fingerprint)
            return new("ServerFingerprint","Focus confirmed fingerprint",
                "Independently verify the host key using a trusted channel. Focusing does not trust or accept it.");
        return step switch
        {
            0=>new("ServerHost","Focus server address",
                "Enter your own private server address and account. No connection has been attempted."),
            1=>new("WizardReadIdentityButton","Focus identity reader",
                "Read the observed key first. The observed network fingerprint alone is not proof."),
            2=>new("ServerLoginPassword","Focus SSH sign-in",
                "Enter a one-time credential or choose an existing key. This action only changes focus."),
            3=>new("WizardReconnectButton","Focus SSH verification",
                "SSH verification requires its own separate action; focus alone makes no connection."),
            4=>new("ServerStaging","Focus staging folder",
                "Choose a safe private staging folder. No folders are created by focusing."),
            _=>new("WizardViewReleasesButton","Focus available releases",
                "Review compatible releases separately. Nothing is downloaded or deployed by focusing.")
        };
    }
}
