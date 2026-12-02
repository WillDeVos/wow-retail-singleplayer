using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Real native WPF geometry check, no clients, SSH, or preferences mutated.</summary>
public static class ServerWizardLayoutProbe
{
    public sealed record Report(bool Passed, string Detail, int StepsChecked,
        bool NoPageScrollViewer, bool NavigationVisible, bool ContentFits);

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
                Width=size.Item1,Height=size.Item2,ShowInTaskbar=false,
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
                    var fit=panel.ActualHeight<=content.ActualHeight-12;
                    navVisible &=visible;
                    contentFits &=fit;
                    steps++;
                    details.Add($"{size.Item1}x{size.Item2} stage {step+1}: panel {panel.ActualHeight:F0} in {content.ActualHeight:F0}, navigation {visible}, fits {fit}");
                }
                window.SetWizardForQa(1);
                window.OpenFingerprintForQa();
                window.UpdateLayout();
                var identityFits=window.WizardFingerprintPanel.ActualHeight<=content.ActualHeight-12;
                contentFits &=identityFits;
                steps++;
                details.Add($"{size.Item1}x{size.Item2} independently verified identity fits {identityFits}");
                window.SetWizardForQa(1);
                window.OpenAdvancedForQa();
                window.UpdateLayout();
                var advancedFits=window.WizardAdvancedPanel.ActualHeight<=content.ActualHeight-12;
                contentFits &=advancedFits;
                steps++;
                details.Add($"{size.Item1}x{size.Item2} advanced tools fits {advancedFits}");
            }
            finally { window.Close(); }
        }
        return new Report(noScroll&&navVisible&&contentFits,
            string.Join("; ",details),steps,noScroll,navVisible,contentFits);
    }
}
