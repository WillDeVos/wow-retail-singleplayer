using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Actual WPF wizard view checks with synthetic results; no SSH or disk changes.</summary>
public static class ServerWizardLayoutProbe
{
    public sealed record Report(bool Passed,string Detail,int StepsChecked,
        bool NoPageScrollViewer,bool NavigationVisible,bool ContentFits);

    private static bool Fits(StackPanel panel,Border available,out double lastBottom)
    {
        var last=panel.Children.OfType<FrameworkElement>()
            .LastOrDefault(x=>x.Visibility==Visibility.Visible && x.ActualHeight>0);
        lastBottom=last is null?double.PositiveInfinity:
            last.TranslatePoint(new Point(0,last.ActualHeight),panel).Y;
        var viewport=available.ActualHeight-available.Padding.Top-available.Padding.Bottom;
        return panel.IsVisible && last is not null &&
            lastBottom<=viewport+1 && panel.DesiredSize.Height<=viewport+1;
    }

    public static Report Run()
    {
        var noScroll=true;
        var navVisible=true;
        var contentFits=true;
        var count=0;
        var notes=new List<string>();
        foreach(var size in new[]{(1200.0,860.0),(1100.0,800.0)})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=size.Item1,Height=size.Item2,WindowState=WindowState.Normal,
                ShowInTaskbar=false,ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                window.MainTabs.SelectedItem=window.ServersTab;
                window.Show();
                window.UpdateLayout();
                var root=window.ServersTab.Content as Grid
                    ?? throw new InvalidOperationException("Wizard not a WPF Grid.");
                noScroll &= !root.Children.OfType<ScrollViewer>().Any();
                var content=root.Children.OfType<Border>()
                    .Single(x=>Grid.GetRow(x)==2);
                void Evaluate(string phase,StackPanel panel)
                {
                    window.UpdateLayout();
                    var nav=(window.WizardBackButton.IsVisible &&
                        (window.WizardNextButton.IsVisible ||
                         window.WizardReconnectButton.IsVisible ||
                         window.WizardScanFailureActions.IsVisible)) ||
                         (phase=="optional advanced controls" &&
                          window.NavTools.IsVisible);
                    var fit=Fits(panel,content,out var bottom);
                    navVisible&=nav;
                    contentFits&=fit;
                    count++;
                    notes.Add($"{size.Item1}x{size.Item2} {phase} nav={nav} fits={fit} "+
                        $"bottom={bottom:F0} viewport={content.ActualHeight:F0}");
                }
                for(var step=0;step<6;step++)
                {
                    window.SetWizardForQa(step);
                    var panel=step switch{
                        0=>window.WizardConnectionPanel,
                        1=>window.WizardIdentityPanel,
                        2=>window.WizardSignInPanel,
                        3=>window.WizardVerifyPanel,
                        4=>window.WizardPreparePanel,
                        _=>window.WizardReadyPanel
                    };
                    Evaluate($"step {step+1}/6",panel);
                }
                window.SetWizardForQa(1);
                window.OpenFingerprintForQa();
                Evaluate("independent host key",window.WizardFingerprintPanel);
                window.SetWizardForQa(1);
                window.OpenAdvancedForQa();
                Evaluate("optional advanced controls",window.WizardAdvancedPanel);

                window.SetSyntheticConnectedServerForQa(false);
                Evaluate("successful inspection",window.WizardVerifyPanel);
                window.SetSyntheticInspectionErrorForQa();
                Evaluate("inspection error with retry",window.WizardVerifyPanel);
                window.SetSyntheticConnectedServerForQa(false);
                window.SetWizardForQa(4);
                window.SetSyntheticStagingForQa(true);
                Evaluate("existing staging folder",window.WizardPreparePanel);
                window.SetWizardForQa(5);
                Evaluate("final readiness summary",window.WizardReadyPanel);
            }
            finally{window.Close();}
        }
        var passed=noScroll&&navVisible&&contentFits&&count==24;
        return new Report(passed,string.Join("; ",notes),count,
            noScroll,navVisible,contentFits);
    }
}
