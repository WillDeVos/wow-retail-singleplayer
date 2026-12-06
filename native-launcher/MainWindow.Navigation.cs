using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    // Geometry-only reveal. Use the actual original compact ScrollViewer:
    // nested release lists may scroll internally, and WPF BringIntoView alone
    // can stop at an inner presenter in a 910x512 stream viewport.
    private void RevealInCompactWorkspace(Control target)
    {
        if(MainTabs.SelectedItem is not TabItem tab
           || !_compactViewers.TryGetValue(tab,out var viewport)
           || !IsWithin(target,viewport)
           || viewport.ViewportHeight<=1 || viewport.ScrollableHeight<=0)
            return;
        try
        {
            var position=target.TranslatePoint(new Point(0,0),viewport);
            if(!double.IsFinite(position.Y))return;
            const double breathingRoom=12;
            var bottom=position.Y+target.ActualHeight;
            var offset=viewport.VerticalOffset;
            if(position.Y<breathingRoom)
                viewport.ScrollToVerticalOffset(
                    Math.Clamp(offset+position.Y-breathingRoom,0,viewport.ScrollableHeight));
            else if(bottom>viewport.ViewportHeight-breathingRoom)
                viewport.ScrollToVerticalOffset(
                    Math.Clamp(offset+bottom-viewport.ViewportHeight+breathingRoom,
                               0,viewport.ScrollableHeight));
        }
        catch(InvalidOperationException)
        {
            // A tab may have become unrealized while navigating. Never reveal
            // another workspace's stale control or initiate an action.
        }
    }

    private void RestoreWizardFocusAfterLayout()
    {
        if(_controllerFocusedControl is null || MainTabs.SelectedItem!=ServersTab
            || AllTasksOverlay.Visibility==Visibility.Visible)return;
        if(IsUsableControllerControl(_controllerFocusedControl))return;
        var panel=_advancedServerOpen?WizardAdvancedPanel:
            _fingerprintPanelOpen?WizardFingerprintPanel:_wizardStep switch
            {
                0=>WizardConnectionPanel,
                1=>WizardIdentityPanel,
                2=>WizardSignInPanel,
                3=>WizardVerifyPanel,
                4=>WizardPreparePanel,
                _=>WizardReadyPanel
            };
        var first=WalkInteractiveControls(panel).FirstOrDefault(IsUsableControllerControl);
        if(first is not null)FocusAndReveal(first);
    }

    private void ScheduleWizardFocusRecovery()
    {
        if(_controllerFocusedControl is null || MainTabs.SelectedItem!=ServersTab)return;
        Dispatcher.BeginInvoke(new Action(RestoreWizardFocusAfterLayout),
            DispatcherPriority.Loaded);
    }

    // QA-only, source-backed entry points. Never perform privileged clicks.
    internal void RecoverWizardFocusForQa()=>RestoreWizardFocusAfterLayout();
    internal void SetWizardStepForQa(int step)=>SetWizardStep(step);
    internal ScrollViewer? CompactViewerForQa(TabItem tab)=>
        _compactViewers.TryGetValue(tab,out var viewer)?viewer:null;
    internal void RevealFocusForQa(Control control)=>FocusAndReveal(control);
}
