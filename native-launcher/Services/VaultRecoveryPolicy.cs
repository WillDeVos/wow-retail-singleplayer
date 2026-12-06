using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Decision-only policy for a deliberate user-initiated vault selection.
/// Never scans, changes, downloads, launches or removes any client files.
/// </summary>
internal enum VaultRecoveryAction
{
    RejectUnverified,
    UseVerifiedSelection,
    ConfirmExplicitVersionChange
}

internal static class VaultRecoveryPolicy
{
    internal static VaultRecoveryAction Decide(
        string? savedCopyRoot, ClientCopyReceipt? explicitlyChosen)
    {
        if (explicitlyChosen is null
            || !explicitlyChosen.FullSha256Verified
            || !string.Equals(explicitlyChosen.Phase, "Verified", StringComparison.Ordinal)
            || string.IsNullOrWhiteSpace(explicitlyChosen.CopyRoot))
            return VaultRecoveryAction.RejectUnverified;

        // A selected alternative must be approved; it is never a fallback
        // performed by automatic discovery or by choosing a parent directory.
        return !string.IsNullOrWhiteSpace(savedCopyRoot)
            && !string.Equals(savedCopyRoot, explicitlyChosen.CopyRoot,
                StringComparison.OrdinalIgnoreCase)
            ? VaultRecoveryAction.ConfirmExplicitVersionChange
            : VaultRecoveryAction.UseVerifiedSelection;
    }
}
