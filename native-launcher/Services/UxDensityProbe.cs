using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WoWRetailLauncher.Services;

/// <summary>Measures real native WPF foreground action density, navigation and
/// keyboard-accessible secondary command menus without SSH or game data.</summary>
public static class UxDensityProbe
{
    public sealed record Report(bool Passed,int VisiblePrimaryNavigation,
        int OverviewDirectActions,int ConnectedServerDirectActions,
        int ToolMenuCommands,int ServerMenuCommands,int ClientMenuCommands,
        int ReleaseMenuCommands,bool MenuContrastReadable,
        bool AdaptiveSafePrimaryAction,bool HiddenPagesReachable,
        string Detail);

    public static Report Run()
    {
        var window=new MainWindow(skipStartup:true)
        {
            Width=1200,Height=860,WindowState=WindowState.Normal,
            ShowInTaskbar=false,ShowActivated=false,Left=-10000,Top=-10000
        };
        try
        {
            window.Show();
            window.MainTabs.SelectedItem=window.OverviewTab;
            window.UpdateLayout();

            var primaryNav=new[]{
                window.NavOverview,window.NavClient,window.NavServers,
                window.NavReleases,window.NavTools
            }.Count(x=>x.IsVisible && x.ActualHeight>=25);
            var hiddenPages=new[]{
                window.NavConsole,window.NavBackups,window.NavPlayers,
                window.NavSettings
            }.All(x=>x.Visibility==Visibility.Collapsed);
            var overviewActions=new[]{
                window.NextStepButton,window.OverviewInstallUpdateButton
            }.Count(x=>x.IsVisible);
            var tools=window.NavTools.ContextMenu;
            var server=window.ServerMoreActionsButton.ContextMenu;
            var client=window.ClientMoreActionsButton.ContextMenu;
            var releases=window.ReleaseMoreActionsButton.ContextMenu;
            int Count(ContextMenu? menu) => menu?.Items.OfType<MenuItem>().Count()??0;
            var toolsCount=Count(tools);
            var serverCount=Count(server);
            var clientCount=Count(client);
            var releasesCount=Count(releases);
            var toolsAccessible=tools?.Items.OfType<MenuItem>().Select(x=>x.Header?.ToString())
                .ToHashSet()??new HashSet<string>();
            var pagesReachable=hiddenPages &&
                toolsAccessible.Contains("SSH terminal") &&
                toolsAccessible.Contains("Backups and restore") &&
                toolsAccessible.Contains("Player accounts") &&
                toolsAccessible.Contains("Settings and source");

            // Popup is detached from the window. Verify the app-level dark style
            // actually resolves for visible MenuItems, not just for the XAML text.
            var menuContrast=false;
            if(tools is not null)
            {
                tools.PlacementTarget=window.NavTools;
                tools.IsOpen=true;
                window.UpdateLayout();
                var first=tools.Items.OfType<MenuItem>().FirstOrDefault();
                menuContrast=first?.Foreground is SolidColorBrush fg &&
                    tools.Background is SolidColorBrush bg &&
                    Contrast(fg.Color,bg.Color)>=4.5;
                tools.IsOpen=false;
            }

            window.MainTabs.SelectedItem=window.ServersTab;
            window.SetSyntheticConnectedServerForQa(false);
            window.UpdateLayout();
            var connectedActions=new[]{
                window.WizardNextButton,window.WizardReconnectButton,
                window.WizardRetryInspectionButton,window.WizardSkipInspectionButton,
                window.PrepareWorkspaceButton,window.ServerMoreActionsButton,
                window.InspectServerButton
            }.Count(x=>x.IsVisible);
            var firstStep=window.WizardNextButton.Content?.ToString()
                =="Continue to server preparation" &&
                !window.ServerMoreActionsButton.IsVisible;
            window.SetWizardForQa(4);
            var emptyFolderStep=window.WizardNextButton.Content?.ToString()
                =="Prepare private folder" &&
                window.WizardPreparePanel.IsVisible;
            window.SetSyntheticStagingForQa(true);
            var existingFolderStep=window.WizardNextButton.Content?.ToString()
                =="Continue to readiness";
            window.SetSyntheticConnectedServerForQa(true);
            window.SetWizardForQa(4);
            var hasServices=window.WizardNextButton.Content?.ToString()
                =="Review discovered server readiness";
            window.SetSyntheticInspectionErrorForQa();
            window.UpdateLayout();
            var failedInspectionRecovery=window.WizardRetryInspectionButton.IsVisible &&
                window.WizardSkipInspectionButton.IsVisible &&
                !window.WizardNextButton.IsVisible;
            window.SetSyntheticConnectedServerForQa(false);
            window.SetWizardForQa(5);
            var summaryExplicit=!window.WizardReadyNext.Text.Contains("can play",StringComparison.OrdinalIgnoreCase)
                && window.WizardNextButton.Content?.ToString()=="Finish server preparation";
            var adaptive=firstStep&&emptyFolderStep&&existingFolderStep&&hasServices
                &&failedInspectionRecovery&&summaryExplicit;

            var success=primaryNav==5 && overviewActions==1 &&
                connectedActions==1 && toolsCount>=7 && serverCount>=7 &&
                clientCount>=4 && releasesCount>=3 &&
                menuContrast && adaptive && pagesReachable;
            return new Report(success,primaryNav,overviewActions,connectedActions,
                toolsCount,serverCount,clientCount,releasesCount,menuContrast,
                adaptive,pagesReachable,success
                    ? "Five navigation choices; one Home action; one sequential server action; "
                      +"every secondary tool available and readable"
                    : "Navigation, command grouping, contrast or adaptive action density failed");
        }
        finally {window.Close();}
    }

    private static double Contrast(Color a,Color b)
    {
        static double Channel(byte c)
        {
            var value=c/255.0;
            return value<=0.04045?value/12.92:Math.Pow((value+0.055)/1.055,2.4);
        }
        static double Luminance(Color c) =>
            .2126*Channel(c.R)+.7152*Channel(c.G)+.0722*Channel(c.B);
        var x=Luminance(a);var y=Luminance(b);
        return (Math.Max(x,y)+.05)/(Math.Min(x,y)+.05);
    }
}
