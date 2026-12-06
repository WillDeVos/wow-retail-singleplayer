using System.Windows;

namespace WoWRetailLauncher.Services;

/// <summary>Original off-screen WPF UI; synthetic controller actions only.</summary>
public static class LauncherControllerLayoutProbe
{
    public sealed record Scenario(int ScalePercent,bool TouchTargets,bool FocusVisible,
        bool HubDismissesOnB,bool AInvokesExistingClick,bool WorkspaceBackWorks,bool RootBackSafe);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        var scenarios=new List<Scenario>();
        foreach(var scale in new[]{100,125,150})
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
                window.UpdateLayout();
                var touch=window.AllTasksButton.MinHeight>=44 &&
                    window.NavOverview.MinHeight>=44 &&
                    window.HubCloseButton.MinHeight>=44 &&
                    window.HubSearchBox.MinHeight>=44;
                window.OpenTaskHubForQa();
                window.UpdateLayout();
                window.ControllerActionForQa(LauncherPadAction.Down);
                var focused=window.ControllerFocusedControlNameForQa;
                var visual=focused is not null &&
                    window.AllTasksOverlay.IsVisible;
                window.ControllerActionForQa(LauncherPadAction.Back);
                var dismissed=!window.AllTasksOverlay.IsVisible;
                window.OpenTaskHubForQa();
                window.UpdateLayout();
                window.ControllerActionForQa(LauncherPadAction.Down);
                // The expanded controller traversal includes the task-hub
                // TextBox; explicitly choose Close to verify original WPF Click.
                window.SetControllerFocusForQa(window.HubCloseButton);
                var onClose=window.ControllerFocusedNameForQa=="HubCloseButton";
                window.ControllerActionForQa(LauncherPadAction.Activate);
                var activated=onClose && !window.AllTasksOverlay.IsVisible;
                window.MainTabs.SelectedIndex=0;
                window.ResetControllerHistoryForQa();
                window.MainTabs.SelectedItem=window.SettingsTab;
                window.ControllerActionForQa(LauncherPadAction.Back);
                var workBack=window.MainTabs.SelectedIndex==0;
                window.ResetControllerHistoryForQa();
                window.ControllerActionForQa(LauncherPadAction.Back);
                var rootSafe=window.MainTabs.SelectedIndex==0 &&
                    !window.AllTasksOverlay.IsVisible;
                scenarios.Add(new Scenario(scale,touch,visual,dismissed,
                    activated,workBack,rootSafe));
            }
            finally{window.Close();}
        }
        return new Report(scenarios.Count==3 && scenarios.All(x=>
            x.TouchTargets && x.FocusVisible && x.HubDismissesOnB
            && x.AInvokesExistingClick && x.WorkspaceBackWorks && x.RootBackSafe),
            true,scenarios.Count,scenarios);
    }
}
