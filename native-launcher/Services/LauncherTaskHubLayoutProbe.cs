using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real STA WPF visual-tree acceptance of the in-window All Tasks hub.
/// Uses synthetic UI state only: no owner paths, client, SSH or credentials.
/// The scaled viewports emulate the logical available area on 1920x1080.
/// </summary>
public static class LauncherTaskHubLayoutProbe
{
    public sealed record Scenario(
        int ScalePercent, int VisibleTasks, bool OverlayVisible,
        bool TaskButtonsVisible, bool CardFits, bool SearchWorks,
        bool EmptySearchExplained, bool TabUnchangedOnDismiss,
        bool SameWorkspaceFocusRestored, bool CrossWorkspaceFocusRestored,
        bool MissingFocusFallbackRestored);
    public sealed record Report(bool Passed, bool SyntheticOnly,
        int ViewportsChecked, IReadOnlyList<Scenario> Scenarios);

    private static Button? FindButton(DependencyObject node)
    {
        if(node is Button button) return button;
        for(var i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
        {
            var found=FindButton(VisualTreeHelper.GetChild(node,i));
            if(found is not null) return found;
        }
        return null;
    }

    public static Report Run()
    {
        var cases=new List<Scenario>();
        foreach(var scale in new[] {100,125,150})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=1920.0*100/scale,Height=1080.0*100/scale,
                WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                window.Show();
                window.MainTabs.SelectedItem=window.OverviewTab;
                window.OpenTaskHubForQa();
                window.UpdateLayout();

                var buttonsVisible=true;
                var count=window.HubTaskItems.Items.Count;
                for(var i=0;i<count;i++)
                {
                    if(window.HubTaskItems.ItemContainerGenerator.ContainerFromIndex(i)
                        is not DependencyObject container)
                    {
                        buttonsVisible=false;
                        continue;
                    }
                    var button=FindButton(container);
                    if(button is null || !button.IsVisible
                        || button.ActualWidth<180 || button.ActualHeight<44)
                    {
                        buttonsVisible=false;
                        continue;
                    }
                    var offset=button.TranslatePoint(new Point(0,0),window.HubCard);
                    buttonsVisible &=
                        offset.X>=-1 && offset.Y>=-1
                        && offset.X+button.ActualWidth<=window.HubCard.ActualWidth+1
                        && offset.Y+button.ActualHeight<=window.HubCard.ActualHeight+1;
                }

                var visible=window.AllTasksOverlay.IsVisible
                    && window.HubTaskItems.IsVisible && window.HubSearchBox.IsVisible;
                var fits=window.HubCard.ActualHeight>200
                    && window.HubCard.ActualHeight<=window.WorkbenchRoot.ActualHeight-16
                    && window.HubTaskItems.ActualHeight>100
                    && window.HubTaskItems.ActualHeight<=window.HubCard.ActualHeight;

                window.SearchTaskHubForQa("backup");
                window.UpdateLayout();
                var searchWorks=window.HubTaskItems.Items.Count==1;
                window.SearchTaskHubForQa("this task absolutely does not exist");
                window.UpdateLayout();
                var emptyExplained=window.HubTaskItems.Items.Count==0
                    && window.HubEmptyMessage.IsVisible;
                var originalIndex=window.MainTabs.SelectedIndex;
                window.CloseTaskHubForQa();
                window.UpdateLayout();
                var dismissed=window.AllTasksOverlay.Visibility==Visibility.Collapsed
                    &&window.MainTabs.SelectedIndex==originalIndex;

                // Choosing the task for the already-open workspace must return
                // focus from the disappearing overlay to its prior safe control.
                window.TrackWorkspaceFocusForQa(window.NextStepButton);
                window.OpenTaskHubForQa();
                window.NavigateToHubTaskForQa("overview");
                window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var samePage=window.MainTabs.SelectedItem==window.OverviewTab
                    &&window.AllTasksOverlay.Visibility==Visibility.Collapsed
                    &&ReferenceEquals(window.ControllerFocusedControlForQa,
                        window.NextStepButton);

                // A task for another workspace must restore that workspace's
                // own prior focus after its WPF visual tree is realized.
                window.MainTabs.SelectedItem=window.AccountsTab;
                window.UpdateLayout();
                window.TrackWorkspaceFocusForQa(window.SoapUsername);
                window.MainTabs.SelectedItem=window.OverviewTab;
                window.UpdateLayout();
                window.TrackWorkspaceFocusForQa(window.NextStepButton);
                window.OpenTaskHubForQa();
                window.NavigateToHubTaskForQa("accounts");
                window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var otherPage=window.MainTabs.SelectedItem==window.AccountsTab
                    &&window.AllTasksOverlay.Visibility==Visibility.Collapsed
                    &&ReferenceEquals(window.ControllerFocusedControlForQa,
                        window.SoapUsername);

                // If that remembered account field is no longer available,
                // focus must still land on a usable control in Accounts.
                window.ForgetWorkspaceFocusForQa(window.MainTabs.SelectedIndex);
                window.OpenTaskHubForQa();
                window.NavigateToHubTaskForQa("accounts");
                window.Dispatcher.Invoke(()=>{},DispatcherPriority.ApplicationIdle);
                var fallback=window.MainTabs.SelectedItem==window.AccountsTab
                    &&window.AllTasksOverlay.Visibility==Visibility.Collapsed
                    &&window.HasUsableFocusWithinForQa(window.AccountsTab);

                cases.Add(new Scenario(scale,count,visible,buttonsVisible,
                    fits,searchWorks,emptyExplained,dismissed,samePage,otherPage,
                    fallback));
            }
            finally
            {
                window.Close();
            }
        }
        return new Report(cases.Count==3 && cases.All(x=>
                x.VisibleTasks==LauncherTaskCatalog.All.Count
                && x.OverlayVisible && x.TaskButtonsVisible && x.CardFits
                && x.SearchWorks && x.EmptySearchExplained
                && x.TabUnchangedOnDismiss && x.SameWorkspaceFocusRestored
                && x.CrossWorkspaceFocusRestored
                && x.MissingFocusFallbackRestored),
            true,cases.Count,cases);
    }
}
