using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Real native WPF geometry check, no clients, SSH, or preferences mutated.</summary>
public static class ServerWizardLayoutProbe
{
    public sealed record Report(bool Passed, string Detail, int StepsChecked,
        bool NoPageScrollViewer, bool NavigationVisible, bool ContentFits);

    // StackPanel.ActualHeight can be stretched by its Grid parent. Instead test
    // the actual last child position and the panel's measured desired height.
    private static bool PanelFits(StackPanel panel,Border available,out double lastBottom)
    {
        var last=panel.Children.OfType<FrameworkElement>()
            .LastOrDefault(x=>x.Visibility==Visibility.Visible && x.ActualHeight>0);
        lastBottom=last is null?double.PositiveInfinity:
            last.TranslatePoint(new Point(0,last.ActualHeight),panel).Y;
        var viewport=available.ActualHeight-available.Padding.Top-available.Padding.Bottom;
        return last is not null && lastBottom<=viewport+0.1
            && panel.DesiredSize.Height<=viewport+0.1;
    }
    public static Report Run()
    {
        var noScroll=true;
        var navVisible=true;
        var contentFits=true;
        var steps=0;
        var details=new List<string>();
        var app=Application.Current
            ?? throw new InvalidOperationException("WPF Application not initialized.");
        foreach(var size in new[]{(1200.0,860.0),(1100.0,800.0)})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=size.Item1,Height=size.Item2,WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                window.MainTabs.SelectedItem=window.ServersTab;
                window.Show();
                window.UpdateLayout();
                var root=window.ServersTab.Content as Grid
                    ?? throw new InvalidOperationException("Server tab content must be a fixed Grid.");
                noScroll &= !root.Children.OfType<ScrollViewer>().Any();
                var content=root.Children.OfType<Border>()
                    .Single(x=>Grid.GetRow(x)==2);
                for(var step=0;step<4;step++)
                {
                    window.SetWizardForQa(step);
                    window.UpdateLayout();
                    var panel=step switch {
                        0=>window.WizardConnectionPanel,
                        1=>window.WizardIdentityPanel,
                        2=>window.WizardSignInPanel,
                        _=>window.WizardVerifyPanel
                    };
                    var visible=window.WizardNextButton.IsVisible
                        && window.WizardBackButton.IsVisible
                        && window.WizardAdvancedButton.IsVisible
                        && window.WizardNextButton.ActualHeight>0;
                    // R67: verify real post-auth server discovery content, not
                    // only the short pre-login placeholder.
                    if(step==3)
                    {
                        window.ServerInspectionTitle.Text="Existing server services detected";
                        window.ServerInspectionDetails.Text=
                            "Linux: Linux (x86_64), CPUs: 8, free home disk: 125G\n"+
                            "Existing processes: worldserver running, bnetserver not-seen\n"+
                            "World service: user=active, system=not-found\n"+
                            "Bnet service: user=not-found, system=not-found\n"+
                            "MariaDB/MySQL: service=active, tools=found\n"+
                            "Managed systemd services detected.\n"+
                            "At least one server executable detected on PATH or in standard private folders.";
                        window.ServerCompatibilityNotice.Text=
                            "Server preparation is available now. Your saved game client "+
                            "12.1.7.71240 differs from TrinityCore 12.1.5.70961; "+
                            "this affects gameplay only, not server management or backups.";
                        window.UpdateLayout();
                    }                    var fit=PanelFits(panel,content,out var visibleBottom);
                    navVisible &=visible;
                    contentFits &=fit;
                    steps++;
                    details.Add($"{size.Item1}x{size.Item2} stage {step+1}: last control {visibleBottom:F0} in {content.ActualHeight:F0}, navigation {visible}, fits {fit}");
                }
                window.SetWizardForQa(1);
                window.OpenFingerprintForQa();
                window.UpdateLayout();
                var identityFits=PanelFits(window.WizardFingerprintPanel,content,out var identityBottom);
                contentFits &=identityFits;
                steps++;
                details.Add($"{size.Item1}x{size.Item2} independently verified identity bottom {identityBottom:F0} fits {identityFits}");
                window.SetWizardForQa(1);
                window.OpenAdvancedForQa();
                window.UpdateLayout();
                var advancedFits=PanelFits(window.WizardAdvancedPanel,content,out var advancedBottom);
                contentFits &=advancedFits;
                steps++;
                details.Add($"{size.Item1}x{size.Item2} advanced tools bottom {advancedBottom:F0} fits {advancedFits}");
            }
            finally { window.Close(); }
        }
        return new Report(noScroll&&navVisible&&contentFits,
            string.Join("; ",details),steps,noScroll,navVisible,contentFits);
    }
}
