namespace WoWRetailLauncher.Services;

/// <summary>
/// Pure policy for the original native server wizard's bounded viewport.
/// Real step/mode transitions reset the prior page's scroll position; benign
/// repeated updates of the same step preserve the user's reading position.
/// Neither outcome authorizes a wizard action or touches credentials.
/// </summary>
public static class LauncherWizardTransitionPolicy
{
    public const int FirstStep=0;
    public const int LastStep=5;
    public static bool ResetViewport(int previousStep,int nextStep,
        bool wasAdvanced,bool wasFingerprint)
    {
        if(previousStep is < FirstStep or > LastStep ||
           nextStep is < FirstStep or > LastStep)
            throw new ArgumentOutOfRangeException(nameof(nextStep));
        return previousStep!=nextStep || wasAdvanced || wasFingerprint;
    }

    public static bool SafeStep(int step)=>step is >= FirstStep and <= LastStep;
}
