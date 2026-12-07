using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Original six-step server wizard on actual native STA WPF, synthetic
/// focus only; never opens SSH, a browser or any player/server operation.
/// </summary>
public static class LauncherR196ServerGuidedFocusProbe
{
    public sealed record Scenario(
        string Stage,int DpiPercent,bool OriginalWpf,
        bool TargetExists,bool TargetFocusMatches,bool CueMatches,
        bool ServerLogUnchanged,bool PlayerLogUnchanged,
        bool NoVerifiedServerClaim,bool CurrentWorkspacePreserved,
        bool FooterRemainsInsideOriginalFullHdViewport);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool ServerOrAccountOperationPerformed,
        int OutputWidth,int OutputHeight,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var cases=new List<Scenario>();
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
                owner.MainTabs.SelectedItem=owner.ServersTab;
                var profile=owner.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                var root=owner.WorkbenchRoot;
                root.Width=profile.EffectiveWidthDip;
                root.Height=profile.EffectiveHeightDip;
                root.Measure(new Size(1920,1080));
                root.Arrange(new Rect(0,0,1920,1080));
                root.UpdateLayout();
                var accountLog=owner.AccountsLog.Text;
                var serverLog=owner.ServerLog.Text;
                foreach(var step in Enumerable.Range(0,6))
                {
                    owner.SetWizardForQa(step);
                    owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                    Check(owner,dpi,"step-"+step,accountLog,serverLog,cases);
                }
                owner.SetWizardForQa(1);
                owner.ShowFingerprintForQa();
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                Check(owner,dpi,"independent-fingerprint",accountLog,serverLog,cases);
                owner.SetWizardForQa(5);
                owner.ShowAdvancedForQa();
                owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
                Check(owner,dpi,"optional-services",accountLog,serverLog,cases);
            }
            finally{owner.Close();}
        }
        return new Report(cases.Count==24 && cases.All(x=>
            x.OriginalWpf&&x.TargetExists&&x.TargetFocusMatches&&x.CueMatches
            &&x.ServerLogUnchanged&&x.PlayerLogUnchanged
            &&x.NoVerifiedServerClaim&&x.CurrentWorkspacePreserved
            &&x.FooterRemainsInsideOriginalFullHdViewport),
            true,false,false,1920,1080,cases);
    }

    private static void Check(MainWindow owner,int dpi,string stage,
        string initialAccounts,string initialServer,List<Scenario> cases)
    {
        var target=owner.ServerStepCueTargetForQa;
        var cue=LauncherServerStepFocusPolicy.Evaluate(
            stage=="independent-fingerprint"?1:
            stage=="optional-services"?5:int.Parse(stage["step-".Length..]),
            stage=="independent-fingerprint",stage=="optional-services");
        owner.SetControllerFocusForQa(owner.WizardFocusCurrentButton);
        owner.ControllerActionForQa(LauncherPadAction.Activate);
        owner.Dispatcher.Invoke(new Action(()=>{}),DispatcherPriority.ApplicationIdle);
        var focus=owner.ControllerFocusedControlNameForQa;
        var current=(owner.WizardFocusCurrentButton.Content as string)??"";
        owner.WorkbenchRoot.UpdateLayout();
        var footer=owner.WizardFocusCurrentButton;
        var pos=footer.TransformToAncestor(owner.WorkbenchRoot)
            .Transform(new Point(0,0));
        var wizardPos=footer.TransformToAncestor(owner.ServerWizardLayout)
            .Transform(new Point(0,0));
        var insideWizardClip=owner.ServerWizardLayout.ClipToBounds
            && owner.ServerWizardLayout.RenderSize.Height>220
            && wizardPos.X>=0 && wizardPos.Y>=0
            && wizardPos.X+footer.ActualWidth<=
                owner.ServerWizardLayout.RenderSize.Width+2
            && wizardPos.Y+footer.ActualHeight<=
                owner.ServerWizardLayout.RenderSize.Height+2;        var footerInViewport=owner.ServerWizardLayout.RowDefinitions[2].Height.IsStar
            && owner.ServerWizardLayout.RowDefinitions[5].Height.Value==0
            && insideWizardClip
            && footer.IsVisible && footer.ActualWidth>=100
            && footer.ActualHeight>=44
            && pos.X>=0 && pos.Y>=0
            && pos.X+footer.ActualWidth<=owner.WorkbenchRoot.RenderSize.Width+2
            && pos.Y+footer.ActualHeight<=owner.WorkbenchRoot.RenderSize.Height+2;
        var isReal=owner.MainTabs.Items.Count==8 && owner.WorkbenchRoot is not null;
        cases.Add(new(stage,dpi,isReal,!string.IsNullOrEmpty(target),
            focus==target,current==cue.ButtonLabel,
            owner.ServerLog.Text==initialServer,
            owner.AccountsLog.Text==initialAccounts,
            !owner.ServerSshVerifiedForQa,
            owner.MainTabs.SelectedItem==owner.ServersTab,footerInViewport));
    }
}
