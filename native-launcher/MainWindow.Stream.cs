using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    // Tests lay out THE ORIGINAL compiled WorkbenchRoot, not a reconstruction.
    // The disposable hosted Windows monitor clamps top-level Window width to
    // ~1044 DIP. A separate exact-size logical WPF visual surface allows us
    // to validate the 1920x1080 RP6 target and 125/150% scaled equivalents.
    // This is synthetic geometry, NOT full-HD physical screen acceptance.
    internal void ArrangeOriginalLogicalSurfaceForQa(double widthDip,double heightDip)
    {
        if(!double.IsFinite(widthDip)||!double.IsFinite(heightDip)
           ||widthDip<LauncherWorkspaceLayoutPolicy.MinimumWidthDip
           ||heightDip<LauncherWorkspaceLayoutPolicy.MinimumHeightDip)
            throw new ArgumentOutOfRangeException(nameof(widthDip));
        SetViewportWidthForQa(widthDip);
        // Same original production viewport height policy under the exact
        // synthetic DIP profile, independent of hosted OS Window clamp.
        WizardPanelViewport.MaxHeight=LauncherWizardViewportPolicy.MaximumContentHeightDip(
            widthDip,heightDip);
        WorkbenchRoot.Width=widthDip;
        WorkbenchRoot.Height=heightDip;
        WorkbenchRoot.Measure(new Size(widthDip,heightDip));
        WorkbenchRoot.Arrange(new Rect(0,0,widthDip,heightDip));
        WorkbenchRoot.UpdateLayout();
        RevealFocusedControlAfterResizeForQa();
        WorkbenchRoot.UpdateLayout();
    }
}
