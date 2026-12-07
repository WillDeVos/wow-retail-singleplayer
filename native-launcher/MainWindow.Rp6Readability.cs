using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    // Handheld readability is an app-only setting, not a Windows DPI override.
    // Original WPF windows and gamepad controls remain intact and usable.
    private bool _rp6ReadableMode;
    private bool _rp6ReadabilityReady;
    private LauncherRp6ReadabilityPolicy.Result _lastRp6Profile;

    private void InitializeRp6Readability(bool skipStartup)
    {
        // Original hosted desktop tests opt out. Actual users start in RP6
        // readable mode unless they explicitly saved Desktop mode.
        _rp6ReadableMode = !skipStartup && _settings.Rp6ReadableMode;
        _rp6ReadabilityReady = true;
        RefreshRp6Toolbar();
        if (!skipStartup)
            Loaded += (_,_) => UpdateRp6ReadabilityViewport(
                ActualWidth > 0 ? ActualWidth : Width,
                ActualHeight > 0 ? ActualHeight : Height);
    }

    private void RefreshRp6Toolbar()
    {
        if (Rp6ReadabilityButton is null)return;
        Rp6ReadabilityButton.Content = _rp6ReadableMode ? "RP6 200% ON" : "RP6 mode OFF";
        Rp6ReadabilityButton.ToolTip = _rp6ReadableMode
            ? "RP6 handheld text and touch controls enlarged. Click to return to desktop size."
            : "Enable large RP6 handheld controls; desktop resolution and Sunshine/Apollo remain unchanged.";
        // On a 960-DIP virtual RP6 work area, preserve space for 4 thumb targets.
        TouchKeyboardButton.Content = _rp6ReadableMode ? "Keyboard" : "Touch keyboard";
        AllTasksButton.Content = _rp6ReadableMode ? "Tasks" : "All tasks   Ctrl+K";
        FullScreenButton.Content = _rp6ReadableMode
            ? (_workbenchFullscreen ? "Exit full screen" : "Full screen")
            : (_workbenchFullscreen ? "Exit full screen  Esc" : "Full screen  F11");
    }

    private void ToggleRp6Readability(object sender,RoutedEventArgs e)
    {
        _rp6ReadableMode = !_rp6ReadableMode;
        // Persist ONLY this presentation preference; do not mutate saved
        // remote server config, accounts, provider apps, or game copies.
        _settings.Rp6ReadableMode = _rp6ReadableMode;
        LocalSettings.Save(_settings);
        RefreshRp6Toolbar();
        UpdateRp6ReadabilityViewport(
            ActualWidth > 0 ? ActualWidth : Width,
            ActualHeight > 0 ? ActualHeight : Height);
        Dispatcher.BeginInvoke(new Action(RevealFocusedControlAfterResize),
            DispatcherPriority.Loaded);
        Status(_rp6ReadableMode
            ? "RP6 readable view enabled. Swipe pages vertically or use D-pad to focus actions."
            : "Desktop density restored. RP6 mode can be re-enabled at any time.");
    }

    private static double CurrentDpiScale(Visual reference)
    {
        var dpi=VisualTreeHelper.GetDpi(reference).DpiScaleX;
        return double.IsFinite(dpi) && dpi>0?dpi:1;
    }

    private LauncherRp6ReadabilityPolicy.Result UpdateRp6ReadabilityViewport(
        double widthDip,double heightDip,double? dpiOverride=null)
    {
        if(!double.IsFinite(widthDip) || widthDip<=0)widthDip=Width;
        if(!double.IsFinite(heightDip) || heightDip<=0)heightDip=Height;
        var dpi=dpiOverride ?? CurrentDpiScale(this);
        var profile=LauncherRp6ReadabilityPolicy.ForViewport(
            widthDip,heightDip,dpi,_rp6ReadableMode);
        _lastRp6Profile=profile;
        if(!_rp6ReadabilityReady)return profile;

        if(WorkbenchRoot.LayoutTransform is not ScaleTransform previous
            || Math.Abs(previous.ScaleX-profile.LayoutZoom)>0.001
            || Math.Abs(previous.ScaleY-profile.LayoutZoom)>0.001)
            WorkbenchRoot.LayoutTransform=new ScaleTransform(
                profile.LayoutZoom,profile.LayoutZoom);

        var mode=LauncherWorkspaceLayoutPolicy.ForWidth(
            Math.Max(1,profile.EffectiveWidthDip));
        NavigationColumn.Width=new GridLength(mode.SidebarDip,GridUnitType.Pixel);
        if(WizardPanelViewport is not null)
            WizardPanelViewport.MaxHeight=LauncherWizardViewportPolicy.MaximumContentHeightDip(
                profile.EffectiveWidthDip,profile.EffectiveHeightDip);
        AdjustRp6Header();
        ApplyCompactWorkspaces(profile.EffectiveWidthDip);
        AdjustServerWizardViewport(profile);
        AdjustPlayerFirstViewportHint();
        ScheduleInitialServerAddressReveal();
        PrioritizeRp6Overview();
        RefreshRp6Toolbar();
        return profile;
    }

    // Compact pages measure their content with unbounded height: a star
    // row would otherwise act like Auto and clip the wizard action footer.
    // Bound the ORIGINAL WPF server grid in RP6 mode, leaving the center
    // wizard ScrollViewer to consume a finite star row. Restore natural
    // sizing on desktop without changing any wizard/security operations.
    private void AdjustServerWizardViewport(LauncherRp6ReadabilityPolicy.Result profile)
    {
        if(ServerWizardLayout is null || WizardComputerHeading is null)return;
        // The wizard step banner already says Server details. On a
        // small readable viewport, omit only the redundant second title,
        // retaining the explicit Linux/Windows account security hint.
        WizardComputerHeading.Visibility=_rp6ReadableMode
            ?Visibility.Collapsed:Visibility.Visible;
        ServerWizardLayout.Margin=_rp6ReadableMode
            ?new Thickness(10,4,10,4):new Thickness(14,10,14,10);
        ServerWizardLayout.Height=_rp6ReadableMode
            ?Math.Max(240,profile.EffectiveHeightDip-255)
            :double.NaN;
    }
    // Keep full safety detail in desktop mode; on a 5.5-inch RP6 surface
    // show concise, correct SOAP loopback, SSH and password guidance before
    // the original, unchanged credential fields.
    private void AdjustPlayerFirstViewportHint()
    {
        if(PlayerCompactSafetyHint is null || PlayerAccountHint is null)return;
        PlayerCompactSafetyHint.Visibility=_rp6ReadableMode
            ?Visibility.Visible:Visibility.Collapsed;
        PlayerAccountHint.Visibility=_rp6ReadableMode
            ?Visibility.Collapsed:Visibility.Visible;
    }
    // Keep the fixed wizard footer painted. Navigate only the nested form
    // ScrollViewer so the WHOLE first editable server-address TextBox is
    // visible without scrolling the surrounding compact workspace.
    private void RevealInitialServerAddress()
    {
        if(!_rp6ReadableMode || _wizardStep!=0 ||
            MainTabs.SelectedItem!=ServersTab ||
            !WizardPanelViewport.IsVisible || !ServerHost.IsVisible)
            return;
        WizardPanelViewport.UpdateLayout();
        if(WizardPanelViewport.VerticalOffset>0.1 ||
            WizardPanelViewport.ViewportHeight<=1)return;
        var rect=ServerHost.TransformToAncestor(WizardPanelViewport)
            .TransformBounds(new Rect(new Size(
                ServerHost.ActualWidth,ServerHost.ActualHeight)));
        var delta=rect.Bottom-WizardPanelViewport.ViewportHeight+4;
        if(delta>0.1)
            WizardPanelViewport.ScrollToVerticalOffset(
                WizardPanelViewport.VerticalOffset+delta);
        WizardPanelViewport.UpdateLayout();
    }

    private void ScheduleInitialServerAddressReveal()
    {
        if(!_rp6ReadableMode || _wizardStep!=0)return;
        Dispatcher.BeginInvoke(new Action(RevealInitialServerAddress),
            DispatcherPriority.ContextIdle);
    }

    internal void RevealInitialServerAddressForQa()=>
        RevealInitialServerAddress();
    // The title and four header actions must not compete for one fixed
    // horizontal row on a 5.5-inch RP6 display. Move REAL buttons onto an
    // independent touch/controller row; desktop retains the original header.
    private void AdjustRp6Header()
    {
        if(HeaderRow is null || HeaderActionsPanel is null)return;
        HeaderRow.Height=new GridLength(_rp6ReadableMode?122:68,GridUnitType.Pixel);
        Grid.SetRow(HeaderActionsPanel,_rp6ReadableMode?1:0);
        Grid.SetColumn(HeaderActionsPanel,_rp6ReadableMode?0:1);
        Grid.SetColumnSpan(HeaderActionsPanel,_rp6ReadableMode?2:1);
        HeaderActionsPanel.HorizontalAlignment=_rp6ReadableMode
            ? HorizontalAlignment.Left : HorizontalAlignment.Right;
    }
    private void PrioritizeRp6Overview()
    {
        if(OverviewWorkspace is null)return;
        // The large RP6 first-run guide already provides Server/Player and
        // client next steps. Don't leave a half-visible, duplicate READINESS
        // heading clipped below the screen; desktop preserves all details.
        if(OverviewReadinessDetails is not null)
            OverviewReadinessDetails.Visibility=_rp6ReadableMode
                ?Visibility.Collapsed:Visibility.Visible;
        var cards=OverviewWorkspace.Children.OfType<UniformGrid>().FirstOrDefault();
        var summary=OverviewWorkspace.Children.OfType<Grid>()
            .FirstOrDefault(g=>g.ColumnDefinitions.Count==2);
        if(cards is null || summary is null)return;
        // Put the actual "Continue setup" action FIRST on the small screen.
        // Restore the exact original grid order when desktop mode is selected.
        Grid.SetRow(summary,_rp6ReadableMode?0:1);
        Grid.SetRow(cards,_rp6ReadableMode?1:0);
    }

    // Private hosted-WPF probe: layout of the REAL original UI under simulated
    // output pixels and Windows DPI, no physical RP6 or host changes.
    internal LauncherRp6ReadabilityPolicy.Result SetRp6ReadableForQa(
        double widthDip,double heightDip,double dpiScale,bool enabled)
    {
        _rp6ReadableMode=enabled;
        return UpdateRp6ReadabilityViewport(widthDip,heightDip,dpiScale);
    }

    internal bool IsRp6ReadableForQa=>_rp6ReadableMode;
    internal double Rp6LayoutZoomForQa=>_lastRp6Profile.LayoutZoom;
}
