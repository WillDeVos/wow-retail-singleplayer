namespace WoWRetailLauncher.Services;
public enum LauncherApprovalOutcome { None, Refuse, Approve }
public readonly record struct LauncherApprovalStep(bool YesSelected,LauncherApprovalOutcome Outcome);
// B/Escape are always No. A only approves after Yes has explicit focus.
public static class LauncherApprovalPolicy
{
    public static LauncherApprovalStep Apply(bool yesSelected,LauncherPadAction action) =>
        action switch
        {
            LauncherPadAction.Back=>new(false,LauncherApprovalOutcome.Refuse),
            LauncherPadAction.Left or LauncherPadAction.Up=>new(false,LauncherApprovalOutcome.None),
            LauncherPadAction.Right or LauncherPadAction.Down=>new(true,LauncherApprovalOutcome.None),
            LauncherPadAction.Activate=>yesSelected
                ?new(true,LauncherApprovalOutcome.Approve):new(false,LauncherApprovalOutcome.Refuse),
            _=>new(yesSelected,LauncherApprovalOutcome.None)
        };
}
