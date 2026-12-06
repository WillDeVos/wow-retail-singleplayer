using WoWRetailLauncher.Models;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Select only locally validated historical copy receipts. Never silently
/// substitute another game version when a previously chosen copy disappears.
/// Does not read, write, remove, copy or launch game files.
/// </summary>
internal static class ClientVaultSelectionPolicy
{
    internal static ClientCopyReceipt? Choose(
        IReadOnlyList<ClientCopyReceipt> candidates, string? preferredRoot)
    {
        if (candidates is null)
            throw new ArgumentNullException(nameof(candidates));

        var valid = candidates.Where(c =>
            c.FullSha256Verified
            && string.Equals(c.Phase, "Verified", StringComparison.Ordinal)
            && !string.IsNullOrWhiteSpace(c.CopyRoot));

        if (!string.IsNullOrWhiteSpace(preferredRoot))
        {
            // A saved choice is an explicit version preference. If unavailable
            // or invalid, require re-selection instead of switching versions.
            return valid.FirstOrDefault(c =>
                string.Equals(c.CopyRoot, preferredRoot, StringComparison.OrdinalIgnoreCase));
        }

        // First-run/default: newest verified receipt, independent of input order.
        return valid.OrderByDescending(c => c.LastUpdated).FirstOrDefault();
    }
}
