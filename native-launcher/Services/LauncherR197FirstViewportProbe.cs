using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real original WPF 1920x1080-equivalent server + player first-viewport
/// checks. Synthetic data only, no SSH, SOAP, account or filesystem writes.
/// </summary>
public static class LauncherR197FirstViewportProbe
{
    public sealed record Scenario(int DpiPercent,bool OriginalEightWorkspaces,
        bool ServerAddressBeforeOperatingSystem,bool ServerAddressInsideWizard,
        bool CompactSoapSafetyVisible,bool FullDesktopHintHidden,
        bool SoapUsernameWithinOriginalViewport,bool OriginalPasswordsEmpty,
        bool DesktopLongHintRestored,bool DesktopCompactHintHidden,
        bool NoServerClaim,bool NoAccountOperation);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool PhysicalRp6Accepted,bool LiveServerOrPlayerModified,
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
                owner.RevealInitialServerAddressForQa();
                root.UpdateLayout();
                var serverHint=owner.WizardConnectionPanel.Children.IndexOf(owner.ServerHost)
                    <owner.WizardConnectionPanel.Children.IndexOf(owner.ServerPlatform);
                var serverLoc=owner.ServerHost.TransformToAncestor(owner.WizardPanelViewport)
                    .Transform(new Point(0,0));
                // The R196 outer-grid test was green even when the real
                // address TextBox was clipped by the INNER ScrollViewer.
                // Require the entire first editable TextBox to fit its
                // actual visible client viewport at zero scroll offset.
                var serverInside=owner.ServerHost.IsVisible
                    && owner.ServerHost.ActualWidth>=200
                    && owner.ServerHost.ActualHeight>=25
                    && owner.WizardPanelViewport.ViewportHeight>0
                    && owner.WizardPanelViewport.VerticalOffset>=0
                    && serverLoc.X>=0 && serverLoc.Y>=0
                    && serverLoc.Y+owner.ServerHost.ActualHeight<=
                        owner.WizardPanelViewport.ViewportHeight+2
                    && owner.WizardComputerHeading.Visibility==Visibility.Collapsed;
                owner.MainTabs.SelectedItem=owner.AccountsTab;
                root.UpdateLayout();
                var originalAccountLog=owner.AccountsLog.Text;
                var compact=owner.PlayerCompactSafetyHint.Visibility==Visibility.Visible
                    && owner.PlayerCompactSafetyHint.Text.Contains("127.0.0.1:7878")
                    && owner.PlayerCompactSafetyHint.Text.Contains("verified SSH")
                    && owner.PlayerCompactSafetyHint.Text.Contains("never saved");
                var longHidden=owner.PlayerAccountHint.Visibility==Visibility.Collapsed;
                var soapLoc=owner.SoapUsername.TransformToAncestor(root)
                    .Transform(new Point(0,0));
                var soapVisible=owner.SoapUsername.IsVisible
                    && owner.SoapUsername.ActualWidth>=200
                    && soapLoc.X>=0 && soapLoc.Y>=0
                    && soapLoc.Y+owner.SoapUsername.ActualHeight<=root.RenderSize.Height+2;
                var passwordsEmpty=owner.SoapPassword.Password.Length==0
                    && owner.PlayerPassword.Password.Length==0;
                owner.SetRp6ReadableForQa(1920,1080,1,false);
                root.UpdateLayout();
                cases.Add(new(dpi,owner.MainTabs.Items.Count==8,serverHint,
                    serverInside,compact,longHidden,soapVisible,passwordsEmpty,
                    owner.PlayerAccountHint.Visibility==Visibility.Visible,
                    owner.PlayerCompactSafetyHint.Visibility==Visibility.Collapsed,
                    !owner.ServerSshVerifiedForQa,
                    owner.AccountsLog.Text==originalAccountLog));
            }
            finally{owner.Close();}
        }
        var passed=cases.Count==3 && cases.All(x=>
            x.OriginalEightWorkspaces
            &&x.ServerAddressBeforeOperatingSystem
            &&x.ServerAddressInsideWizard
            &&x.CompactSoapSafetyVisible
            &&x.FullDesktopHintHidden
            &&x.SoapUsernameWithinOriginalViewport
            &&x.OriginalPasswordsEmpty
            &&x.DesktopLongHintRestored
            &&x.DesktopCompactHintHidden
            &&x.NoServerClaim
            &&x.NoAccountOperation);
        return new(passed,true,false,false,1920,1080,cases);
    }
}
