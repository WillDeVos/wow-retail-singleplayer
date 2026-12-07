using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Full original WPF player panel focus and wrap acceptance.
/// Synthetic input only: never calls SOAP, SSH, client or server.</summary>
public static class LauncherR195PlayerFieldJumpProbe
{
    public sealed record Scenario(
        int DpiPercent,bool OriginalPlayerTab,bool AdminHintWraps,
        bool TouchAndGamepadTargets,bool PlayerFieldsJumpedIntoView,
        bool AdministratorFieldsReturnedIntoView,
        bool NoSoapOrAccountCommand,bool CorrectWorkspaceRetained);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool RealServerContacted,int TargetWidth,int TargetHeight,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var dpi in new[]{100,125,150})
        {
            var owner=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,ShowInTaskbar=false,ShowActivated=false,
                Left=-10000,Top=-10000,WindowState=WindowState.Normal
            };
            try
            {
                owner.Show();
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                var profile=owner.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                var root=owner.WorkbenchRoot;
                root.Width=profile.EffectiveWidthDip;
                root.Height=profile.EffectiveHeightDip;
                root.Measure(new Size(1920,1080));
                root.Arrange(new Rect(0,0,1920,1080));
                root.UpdateLayout();
                var original=owner.AccountsLog.Text;
                // R195 initially tested a long desktop paragraph. R197's
                // original RP6 presentation deliberately shows concise
                // safety guidance so the credential fields are visible.
                // Verify whichever actual safety hint is on screen, not an
                // offscreen/collapsed paragraph. The real safety rules stay.
                var compact=owner.PlayerCompactSafetyHint.IsVisible
                    && owner.PlayerAccountHint.Visibility==Visibility.Collapsed
                    && owner.PlayerCompactSafetyHint.TextWrapping==TextWrapping.Wrap
                    && owner.PlayerCompactSafetyHint.ActualHeight>=
                        owner.PlayerCompactSafetyHint.FontSize
                    && owner.PlayerCompactSafetyHint.Text.Contains("127.0.0.1:7878")
                    && owner.PlayerCompactSafetyHint.Text.Contains("verified SSH")
                    && owner.PlayerCompactSafetyHint.Text.Contains("never saved");
                var desktop=owner.PlayerAccountHint.IsVisible
                    && owner.PlayerCompactSafetyHint.Visibility==Visibility.Collapsed
                    && owner.PlayerAccountHint.TextWrapping==TextWrapping.Wrap
                    && owner.PlayerAccountHint.ActualHeight>=
                        owner.PlayerAccountHint.FontSize*2;
                var wrapped=compact||desktop;                var buttons=owner.PlayerJumpToActions.MinHeight>=44
                    && owner.PlayerReturnToAdmin.MinHeight>=44;
                owner.SetControllerFocusForQa(owner.PlayerJumpToActions);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var jumped=owner.ControllerFocusedControlNameForQa=="PlayerUsername"
                    && owner.PlayerUsername.IsVisible;
                owner.SetControllerFocusForQa(owner.PlayerReturnToAdmin);
                owner.ControllerActionForQa(LauncherPadAction.Activate);
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                var returned=owner.ControllerFocusedControlNameForQa=="SoapUsername"
                    && owner.SoapUsername.IsVisible;
                scenarios.Add(new(dpi,owner.MainTabs.Items.Count==8,wrapped,
                    buttons,jumped,returned,owner.AccountsLog.Text==original,
                    owner.MainTabs.SelectedItem==owner.AccountsTab));
            }
            finally { owner.Close(); }
        }
        return new Report(
            scenarios.Count==3 && scenarios.All(x=>
                x.OriginalPlayerTab && x.AdminHintWraps &&
                x.TouchAndGamepadTargets && x.PlayerFieldsJumpedIntoView &&
                x.AdministratorFieldsReturnedIntoView &&
                x.NoSoapOrAccountCommand && x.CorrectWorkspaceRetained),
            true,false,1920,1080,scenarios);
    }
}
