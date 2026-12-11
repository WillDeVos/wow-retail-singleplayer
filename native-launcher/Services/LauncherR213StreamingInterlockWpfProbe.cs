using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace WoWRetailLauncher.Services;

/// <summary>Real original native WPF Buttons/ComboBox/Updates at simulated
/// 1920x1080 100/125/150%-DPI. No registration helper, UAC, actual service
/// restart, update download, Apollo/Sunshine host, network or SOAP/SSH.</summary>
public static class LauncherR213StreamingInterlockWpfProbe
{
    public sealed record Scenario(int DpiPercent,
        bool OnlyReadableMissingCanRegister,
        bool AllUnverifiedAndExistingStatesBlocked,
        bool CustomReadOnlyStaysBlocked,
        bool UacBlocksRegistrationAndRestart,
        bool RestartBlocksRegistrationAndRepeat,
        bool ReadyServiceOnlyEnablesApprovedRestart,
        bool ReleaseNewestResponseWins,
        bool TouchTargetsAndControllerFocus,
        bool NoServerOrPlayerAction,
        bool StreamingActionsBlockBothUpdateButtons,
        bool UpdateBlocksBothProvidersAndRestores,
        bool ManagementRequestsBlockUpdateAndStreaming,
        bool LifecycleBlocksEligibleManagementAndRestores,
        bool PlayerApprovalAndLateResponseBoundToContext,
        bool ServiceApprovalAndLateResponseBoundToContext,
        bool StreamingShortcutFocusesSafeNextStepAndReturns,
        bool HubManagementNavigationFocusOnly,
        bool ListOnlyAndServiceNextStepFocus,
        bool OwnerClientRowsAndServerTools,
        bool NativeEntryAndServerPreflight,
        bool IsolatedServerInstallBundle);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        bool ProviderConfigurationModified,bool LiveProviderContacted,
        bool OwnerLauncherUpdated,bool PhysicalRp6Accepted,
        IReadOnlyList<Scenario> Scenarios);

    public static Report Run()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
           ||LauncherRuntimeChannel.IsRp6PortableQa
           ||!LauncherRuntimeChannel.AllowInPlaceUpdate)
            throw new InvalidOperationException("Hosted original standard WPF only.");
        var cases=new List<Scenario>();
        foreach(var dpi in new[]{100,125,150})
        {
            var win=new MainWindow(skipStartup:true)
            {
                Width=910,Height=512,Left=-10000,Top=-10000,
                ShowInTaskbar=false,ShowActivated=false,
                WindowState=WindowState.Normal
            };
            try
            {
                win.Show();
                win.MainTabs.SelectedItem=win.SettingsTab;
                var profile=win.SetRp6ReadableForQa(
                    1920.0*100/dpi,1080.0*100/dpi,dpi/100.0,true);
                win.WorkbenchRoot.Width=profile.EffectiveWidthDip;
                win.WorkbenchRoot.Height=profile.EffectiveHeightDip;
                win.WorkbenchRoot.Measure(new Size(1920,1080));
                win.WorkbenchRoot.Arrange(new Rect(0,0,1920,1080));
                win.WorkbenchRoot.UpdateLayout();
                void Idle()=>win.Dispatcher.Invoke(new Action(()=>{}),
                    DispatcherPriority.ApplicationIdle);
                var beforeServer=win.ServerLog.Text;
                var beforePlayer=win.AccountsLog.Text;
                StreamingHostDiscovery.Snapshot Snapshot(string status)=>
                    new("Apollo",status,status=="Current"?1:0,status=="Current",
                        "Synthetic read-only state.");
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Missing"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                Idle();
                var missing=win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled;
                var blocked=true;
                foreach(var state in new[]{"Unavailable","NotFound","Stale",
                    "Duplicates","PathConflict","Current"})
                {
                    win.PresentSyntheticStreamingReviewForQa(Snapshot(state));
                    win.ApplySyntheticStreamingActionStateForQa(false);
                    Idle();
                    blocked &= !win.RegisterStreamingButton.IsEnabled
                        && !win.RestartStreamingHostButton.IsEnabled;
                }
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Missing"),custom:true);
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                var custom=!win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled;
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Missing"));
                win.SetSyntheticStreamingRegistrationBusyForQa(true);
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                var uac=!win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled
                    &&!StreamingUiSafety.CanRegister("Missing",true,true,false,false)
                    &&!StreamingUiSafety.CanRestart(true,true,true,false,false);
                win.SetSyntheticStreamingRegistrationBusyForQa(false);
                win.SetSyntheticStreamingRestartBusyForQa(true);
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                var restart=!win.RegisterStreamingButton.IsEnabled
                    &&!win.RestartStreamingHostButton.IsEnabled
                    &&!StreamingUiSafety.CanRegister("Missing",true,false,true,false);
                win.SetSyntheticStreamingRestartBusyForQa(false);
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Current"));
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                var ready=!win.RegisterStreamingButton.IsEnabled
                    &&win.RestartStreamingHostButton.IsEnabled
                    &&!StreamingUiSafety.CanRestart(false,true,false,false,false);
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Missing"));
                win.ApplySyntheticStreamingActionStateForQa(false);
                win.RegisterStreamingButton.Focus();
                Idle();
                var touch=win.RegisterStreamingButton.MinHeight>=44
                    &&win.RestartStreamingHostButton.MinHeight>=44
                    &&win.RegisterStreamingButton.Focusable
                    &&win.RestartStreamingHostButton.Focusable;
                win.MainTabs.SelectedItem=win.ReleasesTab;
                Idle();
                var order=win.VerifySyntheticReleaseOrderForQa();
                Idle();
                // Original Overview and Downloads buttons must share the
                // same interlock, even when the owner changes workspace.
                win.SetSyntheticStreamingRegistrationBusyForQa(true);
                var streamBlocks=!win.SelfUpdateButton.IsEnabled
                    &&!win.OverviewInstallUpdateButton.IsEnabled
                    &&win.SelfUpdateButton.Content?.ToString()=="Finish streaming host action first";
                win.SetSyntheticStreamingRegistrationBusyForQa(false);
                win.SetSyntheticStreamingRestartBusyForQa(true);
                streamBlocks=streamBlocks&&!win.SelfUpdateButton.IsEnabled
                    &&!win.OverviewInstallUpdateButton.IsEnabled;
                win.SetSyntheticStreamingRestartBusyForQa(false);
                streamBlocks=streamBlocks&&win.SelfUpdateButton.IsEnabled
                    &&win.OverviewInstallUpdateButton.IsEnabled;
                win.MainTabs.SelectedItem=win.SettingsTab;
                win.SetSyntheticLauncherUpdateBusyForQa(true);
                var updateBlocks=true;
                foreach(var provider in new[]{"Apollo","Sunshine"})
                {
                    win.PresentSyntheticStreamingReviewForQa(
                        new(provider,"Missing",0,false,"Synthetic read-only state."));
                    win.ApplySyntheticStreamingActionStateForQa(true);
                    Idle();
                    updateBlocks=updateBlocks&&!win.RegisterStreamingButton.IsEnabled
                        &&!win.RestartStreamingHostButton.IsEnabled
                        &&win.StreamingDiscoveryStatus.Text.Contains("Finish the built-in launcher update")
                        &&win.StreamingRestartStatus.Text.Contains("Finish the built-in launcher update");
                }
                win.SetSyntheticLauncherUpdateBusyForQa(false);
                win.PresentSyntheticStreamingReviewForQa(Snapshot("Missing"));
                win.ApplySyntheticStreamingActionStateForQa(true);
                Idle();
                updateBlocks=updateBlocks&&win.RegisterStreamingButton.IsEnabled
                    &&win.RestartStreamingHostButton.IsEnabled
                    &&win.SelfUpdateButton.IsEnabled&&win.OverviewInstallUpdateButton.IsEnabled
                    &&!win.StreamingDiscoveryStatus.Text.Contains("Finish the built-in launcher update")
                    &&!win.StreamingRestartStatus.Text.Contains("Finish the built-in launcher update");
                // Positive original controls; actual handlers are never activated.
                win.SetSyntheticServerStageForQa(true,true);
                win.SetSyntheticServiceObservationForQa("running");
                win.UseRemoteAccounts.IsChecked=false;
                win.SoapUsername.Text="synthetic_admin";
                win.SoapPassword.Password="SyntheticAdmin123";
                win.PlayerUsername.Text="synthetic_hero";
                win.PlayerPassword.Password="SyntheticPlayer123";
                Idle();
                bool ManagementReady()=>win.ServiceStatusButton.IsEnabled
                    &&win.ServiceRestartButton.IsEnabled
                    &&win.ListPlayerAccountsButton.IsEnabled
                    &&win.CreatePlayerAccountButton.IsEnabled&&win.ResetPlayerPasswordButton.IsEnabled;
                bool ManagementBlocked()=>!win.ServiceStatusButton.IsEnabled
                    &&!win.ServiceStartButton.IsEnabled&&!win.ServiceStopButton.IsEnabled
                    &&!win.ServiceRestartButton.IsEnabled
                    &&!win.ListPlayerAccountsButton.IsEnabled
                    &&!win.CreatePlayerAccountButton.IsEnabled&&!win.ResetPlayerPasswordButton.IsEnabled;
                var management=ManagementReady();
                foreach(var provider in new[]{"Apollo","Sunshine"})
                {
                    win.PresentSyntheticStreamingReviewForQa(
                        new(provider,"Missing",0,false,"Synthetic read-only state."));
                    win.ApplySyntheticStreamingActionStateForQa(true);
                    management=management&&win.RegisterStreamingButton.IsEnabled
                        &&win.RestartStreamingHostButton.IsEnabled;
                    foreach(var busy in new[]{(true,false),(false,true)})
                    {
                        win.SetSyntheticManagementBusyForQa(busy.Item1,busy.Item2);
                        win.ApplySyntheticStreamingActionStateForQa(true);
                        Idle();
                        management=management&&ManagementBlocked()
                            &&!win.SelfUpdateButton.IsEnabled&&!win.OverviewInstallUpdateButton.IsEnabled
                            &&!win.RegisterStreamingButton.IsEnabled&&!win.RestartStreamingHostButton.IsEnabled
                            &&win.SelfUpdateButton.Content?.ToString()=="Finish server or player request first";
                        win.SetSyntheticManagementBusyForQa(false,false);
                        win.ApplySyntheticStreamingActionStateForQa(true);
                        management=management&&ManagementReady()
                            &&win.SelfUpdateButton.IsEnabled&&win.OverviewInstallUpdateButton.IsEnabled
                            &&win.RegisterStreamingButton.IsEnabled&&win.RestartStreamingHostButton.IsEnabled;
                    }
                }
                var lifecycle=ManagementReady();
                win.SetSyntheticLauncherUpdateBusyForQa(true);
                lifecycle=lifecycle&&ManagementBlocked()
                    &&win.PlayerActionReadiness.Text.Contains("Finish the current launcher update");
                win.SetSyntheticLauncherUpdateBusyForQa(false);
                lifecycle=lifecycle&&ManagementReady();
                win.SetSyntheticStreamingRegistrationBusyForQa(true);
                lifecycle=lifecycle&&ManagementBlocked();
                win.SetSyntheticStreamingRegistrationBusyForQa(false);
                lifecycle=lifecycle&&ManagementReady();
                win.SetSyntheticStreamingRestartBusyForQa(true);
                lifecycle=lifecycle&&ManagementBlocked();
                win.SetSyntheticStreamingRestartBusyForQa(false);
                lifecycle=lifecycle&&ManagementReady();
                var context=win.VerifySyntheticPlayerContextOwnershipForQa();
                var serviceContext=win.VerifySyntheticServiceContextOwnershipForQa();
                // Original Overview button A and B navigation; no second A
                // on a registration or file-picker target is ever sent.
                var guided=true;
                foreach(var provider in new[]{"Apollo","Sunshine"})
                {
                    foreach(var state in new[]{"Missing","NotFound","Unavailable","Current","Stale"})
                    {
                        win.PresentSyntheticStreamingReviewForQa(
                            new(provider,state,state=="Current"?1:0,state=="Current",
                                "Synthetic read-only state."));
                        win.ApplySyntheticStreamingActionStateForQa(false);
                        win.MainTabs.SelectedItem=win.OverviewTab;
                        Idle();
                        win.ResetControllerHistoryForQa();
                        win.SetControllerFocusForQa(win.OverviewStreamingShortcut);
                        var expected=state=="Missing"?nameof(win.RegisterStreamingButton):
                            state is "NotFound" or "Unavailable"?nameof(win.BrowseStreamingAppListButton):
                            nameof(win.RecheckStreamingEntriesButton);
                        guided=guided&&win.OverviewStreamingShortcut.Content?.ToString()?.Contains(provider)==true
                            &&win.OverviewStreamingShortcut.MinHeight>=44;
                        win.ControllerActionForQa(LauncherPadAction.Activate);
                        Idle();
                        guided=guided&&win.MainTabs.SelectedItem==win.SettingsTab
                            &&win.ControllerFocusedControlNameForQa==expected;
                        win.ControllerActionForQa(LauncherPadAction.Back);
                        Idle();
                        guided=guided&&win.MainTabs.SelectedItem==win.OverviewTab
                            &&win.ControllerBackHistoryDepthForQa==0;
                    var editShortcutsPreserveOverview=true;
                    foreach(var key in new[]{System.Windows.Input.Key.D1,System.Windows.Input.Key.NumPad1,
                        System.Windows.Input.Key.D2,System.Windows.Input.Key.NumPad2,
                        System.Windows.Input.Key.D3,System.Windows.Input.Key.NumPad3})
                    {
                        editShortcutsPreserveOverview &= !win.WorkbenchShortcutForQa(key,
                            System.Windows.Input.ModifierKeys.Control,editingText:true)
                            &&win.MainTabs.SelectedItem==win.OverviewTab;
                    }
                    guided &= editShortcutsPreserveOverview;
                    }
                    win.PresentSyntheticStreamingReviewForQa(
                        new(provider,"Missing",0,false,"Synthetic custom list."),custom:true);
                    win.MainTabs.SelectedItem=win.OverviewTab;
                    Idle();
                    win.ResetControllerHistoryForQa();
                    guided=guided&&win.WorkbenchShortcutForQa(System.Windows.Input.Key.D3,
                        System.Windows.Input.ModifierKeys.Control);
                    Idle();
                    guided=guided&&win.MainTabs.SelectedItem==win.SettingsTab
                        &&win.ControllerFocusedControlNameForQa==nameof(win.RecheckStreamingEntriesButton)
                        &&!win.RegisterStreamingButton.IsEnabled;
                    win.ControllerActionForQa(LauncherPadAction.Back);
                    Idle();
                    guided=guided&&win.MainTabs.SelectedItem==win.OverviewTab;
                }
                guided=guided&&LauncherTaskCatalog.Search("Apollo").Any(t=>t.Id=="settings")
                    &&StreamingEntryReadiness.Review(Snapshot("NotFound")).Decision=="NeedsAppListDiscovery"
                    &&StreamingEntryReadiness.Review(Snapshot("NotFound")).RequiresSeparateApproval
                    &&!StreamingEntryReadiness.Review(Snapshot("NotFound")).CanWriteProviderConfiguration;
                // Use actual generated task buttons with controller A.
                // No second A on a service/account action is ever sent.
                win.MainTabs.SelectedItem=win.OverviewTab;
                Idle();
                win.ResetControllerHistoryForQa();
                win.SetSyntheticServerStageForQa(false,false);
                win.ServerUser.Text="";
                bool OpenHub(string search,string id)
                {
                    win.OpenTaskHubForQa();
                    win.SearchTaskHubForQa(search);
                    Idle();
                    var opened=win.ActivateHubTaskForQa(id);
                    Idle();
                    return opened;
                }
                var hub=OpenHub("manage server services","services")
                    &&win.MainTabs.SelectedItem==win.ServersTab
                    &&win.ControllerFocusedControlNameForQa==nameof(win.ServerUser)
                    &&!win.ServiceStatusButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                hub &=win.MainTabs.SelectedItem==win.OverviewTab;
                win.SetSyntheticServerStageForQa(true,true);
                hub &=OpenHub("manage server services","services")
                    &&win.MainTabs.SelectedItem==win.ServersTab
                    &&win.WizardAdvancedPanel.IsVisible
                    &&win.ControllerFocusedControlNameForQa==nameof(win.ServiceStatusButton)
                    &&win.ServiceStatusButton.IsEnabled;
                hub &=OpenHub("manage server services","services")
                    &&win.WizardAdvancedPanel.IsVisible
                    &&win.ControllerFocusedControlNameForQa==nameof(win.ServiceStatusButton);
                win.MainTabs.SelectedItem=win.OverviewTab;
                Idle();
                win.ResetControllerHistoryForQa();
                win.UseRemoteAccounts.IsChecked=false;
                win.SoapUsername.Text="";
                hub &=OpenHub("player accounts","accounts")
                    &&win.MainTabs.SelectedItem==win.AccountsTab
                    &&win.ControllerFocusedControlNameForQa==nameof(win.SoapUsername);
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                hub &=win.MainTabs.SelectedItem==win.OverviewTab;
                win.UseRemoteAccounts.IsChecked=true;
                win.SetSyntheticServerStageForQa(false,false);
                hub &=OpenHub("player accounts","accounts")
                    &&win.MainTabs.SelectedItem==win.AccountsTab
                    &&win.ControllerFocusedControlNameForQa==nameof(win.PlayerReviewServer)
                    &&!win.ListPlayerAccountsButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                hub &=win.MainTabs.SelectedItem==win.OverviewTab;
                // Explicit read-only listing is independently reachable
                // without a player username/password, via real hub A.
                win.UseRemoteAccounts.IsChecked=false;
                win.SoapUsername.Text="synthetic_admin";
                win.SoapPassword.Clear();
                win.PlayerUsername.Text="";
                win.PlayerPassword.Clear();
                var taskCompletion=OpenHub("list player accounts","account-list")
                    &&win.ControllerFocusedControlNameForQa==nameof(win.SoapPassword)
                    &&!win.ListPlayerAccountsButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                taskCompletion &=win.MainTabs.SelectedItem==win.OverviewTab;
                win.SoapPassword.Password="SyntheticAdmin123";
                taskCompletion &=OpenHub("list player accounts","account-list")
                    &&win.ControllerFocusedControlNameForQa==nameof(win.ListPlayerAccountsButton)
                    &&win.ListPlayerAccountsButton.IsEnabled
                    &&!win.CreatePlayerAccountButton.IsEnabled
                    &&!win.ResetPlayerPasswordButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                taskCompletion &=win.MainTabs.SelectedItem==win.OverviewTab;
                win.UseRemoteAccounts.IsChecked=true;
                taskCompletion &=OpenHub("list player accounts","account-list")
                    &&win.ControllerFocusedControlNameForQa==nameof(win.PlayerReviewServer)
                    &&!win.ListPlayerAccountsButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                taskCompletion &=win.MainTabs.SelectedItem==win.OverviewTab;
                win.SetSyntheticServerStageForQa(true,true);
                taskCompletion &=OpenHub("list player accounts","account-list")
                    &&win.ControllerFocusedControlNameForQa==nameof(win.ListPlayerAccountsButton)
                    &&win.ListPlayerAccountsButton.IsEnabled
                    &&!win.CreatePlayerAccountButton.IsEnabled;
                win.ControllerActionForQa(LauncherPadAction.Back);
                Idle();
                taskCompletion &=win.MainTabs.SelectedItem==win.OverviewTab;
                taskCompletion &=OpenHub("manage server services","services")
                    &&win.ServerStepCueTargetForQa==nameof(win.ServiceStatusButton);
                win.SetControllerFocusForQa(win.WizardFocusCurrentButton);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                taskCompletion &=win.ControllerFocusedControlNameForQa==nameof(win.ServiceStatusButton);
                win.SetSyntheticManagementBusyForQa(true,false);
                taskCompletion &=win.ServerStepCueTargetForQa==nameof(win.ServerService)
                    &&!win.ServiceStatusButton.IsEnabled;
                win.SetSyntheticManagementBusyForQa(false,false);
                taskCompletion &=win.ServerStepCueTargetForQa==nameof(win.ServiceStatusButton);
                win.MainTabs.SelectedItem=win.ClientTab;
                win.SetThreeClientCopiesForQa();
                Idle();
                win.UpdateLayout();
                var list=win.SavedCopiesList;
                var ownerFlow=list.Items.Count==3&&list.SelectedIndex==2
                    &&win.ClientCopyPageLabel.Text.Contains("3 copies")
                    &&!win.NextCopyPageButton.IsVisible&&!win.PreviousCopyPageButton.IsVisible;
                for(var row=0;row<3;row++)
                {
                    var item=list.ItemContainerGenerator.ContainerFromIndex(row) as ListBoxItem;
                    if(item is null){ownerFlow=false;continue;}
                    var top=item.TranslatePoint(new Point(0,0),list).Y;
                    var bottom=item.TranslatePoint(new Point(0,item.ActualHeight),list).Y;
                    var workspaceBottom=item.TranslatePoint(new Point(0,item.ActualHeight),win.ClientWorkspace).Y;
                    ownerFlow &=item.IsVisible&&item.ActualHeight>=44&&top>=0
                        &&bottom<=list.ActualHeight+1&&workspaceBottom<=win.ClientWorkspace.ActualHeight+1;
                }
                win.MainTabs.SelectedItem=win.ServersTab;
                win.SetSyntheticServerStageForQa(true,true);
                win.SetWizardForQa(5);
                Idle();
                ownerFlow &=win.WizardReadyToolsButton.IsVisible&&win.WizardReadyToolsButton.IsEnabled;
                win.SetControllerFocusForQa(win.WizardReadyToolsButton);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                ownerFlow &=win.WizardAdvancedPanel.IsVisible&&win.WizardToolsReturnButton.IsVisible;
                // The original service surface stays compact without a verified package.
                var installAction=win.PrepareInstallBundleButton.IsVisible
                    &&win.PrepareInstallBundleButton.IsEnabled&&!win.StagePreparedInstallButton.IsVisible;
                win.SetSyntheticPreparedInstallForQa();
                Idle();
                installAction &=win.StagePreparedInstallButton.IsVisible&&win.StagePreparedInstallButton.IsEnabled
                    &&!win.RunGuardedProvisioningButton.IsVisible;
                win.SetSyntheticStagedProvisioningForQa();
                Idle();
                installAction &=win.RunGuardedProvisioningButton.IsVisible&&win.RunGuardedProvisioningButton.IsEnabled
                    &&RemoteProvisioning.SelfTest();
                win.SetSyntheticServerStageForQa(false,true);
                Idle();
                installAction &=!win.PrepareInstallBundleButton.IsVisible
                    &&!win.PrepareInstallBundleButton.IsEnabled&&!win.StagePreparedInstallButton.IsVisible
                    &&!win.RunGuardedProvisioningButton.IsVisible;
                win.SetSyntheticServerStageForQa(true,true);
                Idle();
                installAction &=win.PrepareInstallBundleButton.IsVisible
                    &&win.PrepareInstallBundleButton.IsEnabled&&!win.StagePreparedInstallButton.IsVisible;
                win.SetControllerFocusForQa(win.WizardToolsReturnButton);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                ownerFlow &=win.WizardReadyPanel.IsVisible&&!win.WizardAdvancedPanel.IsVisible;
                var preflight=ServerInventoryProbe.ParseLinux("os=Linux\narchive_tool=found\nbuild_tools=incomplete\ndb_service=active\ndb_tools=found\n");
                var nativeEntry=preflight.ArchiveTool=="found"&&preflight.BuildTools=="incomplete"
                    &&preflight.InstallPreparationSummary().Contains("Database authentication, schema")
                    &&ServerInventoryProbe.ParseLinux("os=Linux\narchive_tool=untrusted\n").ArchiveTool=="unknown";
                win.MainTabs.SelectedItem=win.AccountsTab;
                win.SoapUsername.Text="synthetic_admin";
                win.SoapPassword.Password="SyntheticOriginal123";
                Idle();
                win.SetControllerFocusForQa(win.SoapUsername);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                Idle();
                nativeEntry &=win.NativeEntryOpenForQa;
                win.NativeEntryKeyForQa("Clear");win.ControllerActionForQa(LauncherPadAction.Activate);
                win.NativeEntryKeyForQa("1");win.ControllerActionForQa(LauncherPadAction.Right);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                win.NativeEntryKeyForQa("Done");win.ControllerActionForQa(LauncherPadAction.Activate);
                nativeEntry &=!win.NativeEntryOpenForQa&&win.SoapUsername.Text=="2";
                win.SetControllerFocusForQa(win.SoapPassword);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                nativeEntry &=win.NativeEntryOpenForQa&&win.NativeEntryMaskedForQa;
                win.NativeEntryKeyForQa("a");win.ControllerActionForQa(LauncherPadAction.Activate);
                nativeEntry &=win.NativeEntryMaskedForQa;
                win.ControllerActionForQa(LauncherPadAction.Back);
                nativeEntry &=!win.NativeEntryOpenForQa&&win.SoapPassword.Password=="SyntheticOriginal123";
                win.SetControllerFocusForQa(win.SoapPassword);
                win.ControllerActionForQa(LauncherPadAction.Activate);
                win.NativeEntryKeyForQa("b");win.ControllerActionForQa(LauncherPadAction.Activate);
                win.NativeEntryKeyForQa("Done");win.ControllerActionForQa(LauncherPadAction.Activate);
                nativeEntry &=!win.NativeEntryOpenForQa&&win.SoapPassword.Password=="b";
                win.SoapPassword.Clear();
                win.PlayerPassword.Clear();
                var noActions=beforeServer==win.ServerLog.Text
                    &&beforePlayer==win.AccountsLog.Text;
                var installBundle=installAction&&ServerInstallBundleSelfTest.Run();
                cases.Add(new(dpi,missing,blocked,custom,uac,restart,ready,
                    order,touch,noActions,streamBlocks,updateBlocks,management,lifecycle,context,serviceContext,guided,hub,taskCompletion,ownerFlow,nativeEntry,installBundle));
            }
            finally{win.Close();}
        }
        return new Report(cases.Count==3 && cases.All(x=>
            x.OnlyReadableMissingCanRegister
            &&x.AllUnverifiedAndExistingStatesBlocked
            &&x.CustomReadOnlyStaysBlocked
            &&x.UacBlocksRegistrationAndRestart
            &&x.RestartBlocksRegistrationAndRepeat
            &&x.ReadyServiceOnlyEnablesApprovedRestart
            &&x.ReleaseNewestResponseWins
            &&x.TouchTargetsAndControllerFocus
            &&x.NoServerOrPlayerAction
            &&x.StreamingActionsBlockBothUpdateButtons
            &&x.UpdateBlocksBothProvidersAndRestores
            &&x.ManagementRequestsBlockUpdateAndStreaming
            &&x.LifecycleBlocksEligibleManagementAndRestores
            &&x.PlayerApprovalAndLateResponseBoundToContext
            &&x.ServiceApprovalAndLateResponseBoundToContext
            &&x.StreamingShortcutFocusesSafeNextStepAndReturns
            &&x.HubManagementNavigationFocusOnly
            &&x.ListOnlyAndServiceNextStepFocus
            &&x.OwnerClientRowsAndServerTools
            &&x.NativeEntryAndServerPreflight
            &&x.IsolatedServerInstallBundle),
            true,false,false,false,false,cases);
    }
}
