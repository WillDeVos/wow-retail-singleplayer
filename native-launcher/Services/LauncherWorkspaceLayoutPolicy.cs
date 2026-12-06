namespace WoWRetailLauncher.Services;

/// <summary>Pure DPI-independent layout thresholds for the native WPF workbench.</summary>
public readonly record struct LauncherWorkspaceLayout(
    bool StackPanels, bool ScrollWorkspaces, int SidebarDip, int OverviewColumns);

public static class LauncherWorkspaceLayoutPolicy
{
    public const int MinimumWidthDip=910;
    public const int MinimumHeightDip=512;
    public const int StackThresholdDip=1200;
    public const int NarrowSidebarThresholdDip=1050;
    public static LauncherWorkspaceLayout ForWidth(double availableWidth)
    {
        if(!double.IsFinite(availableWidth)||availableWidth<1)
            throw new ArgumentOutOfRangeException(nameof(availableWidth));
        return new LauncherWorkspaceLayout(
            StackPanels:availableWidth<StackThresholdDip,
            ScrollWorkspaces:availableWidth<StackThresholdDip,
            SidebarDip:availableWidth<NarrowSidebarThresholdDip?162:190,
            OverviewColumns:availableWidth<StackThresholdDip?1:3);
    }
}
