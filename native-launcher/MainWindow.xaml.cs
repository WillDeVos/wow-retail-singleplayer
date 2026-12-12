using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow : Window
{
    private readonly ClientManager _client = new();
    private readonly ReleaseClient _releasesClient = new();
    private readonly RemoteServer _remote = new();
    private readonly ServerBackups _backups = new();
    private readonly PlayerAccounts _accounts = new();
    private readonly LauncherSettings _settings = LocalSettings.Load();
    private ClientInspection? _inspection;
    private CancellationTokenSource? _copyCancellation;
    private IReadOnlyList<ProjectRelease> _releases = Array.Empty<ProjectRelease>();
    private bool _releaseMetadataFresh;
    private bool _serverReleaseContext;
    private int _serverReleaseReturnStep=5;
    private int _serverReleasePreviousPlatform;
    private bool NeedsExistingServerDiscovery()=>CurrentServerMatchesVerifiedSession()
        &&(_serverInspected||_optionalFolderJourney||_serverSetupReviewed)&&Platform(ServerPlatform)=="Linux"
        &&_serverInventory?.ManagedServiceDetected!=true;
    private ServerCustomInstallProbe.Finding? _customInstallFinding;
    private bool _customInstallBusy;
    private long _customInstallEpoch;
    private string? _stagedFile;
    private ReleaseAsset? _stagedAsset;
    private string? _stagedReleaseTag;
    private bool _stagedVerifiedThisSession;
    private bool _stagePackageBusy;
    private ServiceObservation? _serviceObservation;
    private long _serviceSelectionEpoch;
    private long _servicePasswordEpoch;
    private long _serviceObservationServerEpoch;
    private bool _serviceActionBusy;
    private ClientCopyReceipt? _selectedCopy;
    private bool _serverSessionVerified;
    // Increment whenever the SSH identity changes or another verification starts.
    // An obsolete async reply may not authenticate a newly edited endpoint.
    private long _serverVerificationEpoch;
    private bool _serverInspected;
    private ServerInventory? _serverInventory;
    private bool _serverInventoryBusy;
    private bool _stagingReady;
    private bool _stagingCheckCompleted;
    private bool _stagingCheckBusy;
    private long _stagingSelectionEpoch;

    // Read-only observations belong to the exact verified connection and
    // folder selection. An edit away and back invalidates a delayed reply.
    private bool InventoryReadCurrent(long epoch)=>
        epoch==_serverVerificationEpoch&&CurrentServerMatchesVerifiedSession();

    private bool StagingReadCurrent(long identityEpoch,long folderEpoch,string folder)=>
        InventoryReadCurrent(identityEpoch)&&folderEpoch==_stagingSelectionEpoch
        &&string.Equals(folder,ServerStaging.Text.Trim(),StringComparison.Ordinal);

    private void RefreshServerSetupDashboard()
    {
        if(WizardReadyOperationalStatus is null||ServerHost is null||ServerUser is null
            ||ServerPort is null||ServerPlatform is null||ServerFingerprint is null
            ||ServerKeyPath is null)return;
        var verified=CurrentServerMatchesVerifiedSession();
        WizardReadyOperationalStatus.Text=ServerSetupReadinessPresentation.Describe(
            verified,_serverInspected?_serverInventory:null,_customInstallFinding,
            _stagingCheckCompleted,_stagingReady);
    }

    private void ClearSetupEvidenceForNewVerification()
    {
        _serverInspected=false;
        _serverInventory=null;
        _customInstallFinding=null;
        _optionalFolderJourney=false;
        _stagingCheckCompleted=false;
        _stagingReady=false;
        _serverSetupReviewed=false;
        _serverScanError=null;
        RefreshServerSetupDashboard();
    }
    private bool _serverSetupReviewed;
    private string? _serverScanError;
    private int _wizardStep;
    // The normal Linux journey reviews install choices before optional
    // folder preparation. Back follows the actual task, not a skipped page.
    private bool _optionalFolderJourney;

    private void ReviewLinuxSetupChoices(string feedback)
    {
        _optionalFolderJourney=true;
        SetWizardStep(5);
        WizardFeedback.Text=feedback;
    }

    private void OpenOptionalStagingFromReady(object sender,RoutedEventArgs e)
    {
        if(_wizardStep!=5||_advancedServerOpen||_stagingCheckBusy
            ||!CurrentServerMatchesVerifiedSession()||Platform(ServerPlatform)!="Linux")return;
        _optionalFolderJourney=true;
        SetWizardStep(4);
        WizardPreparedStatus.Text=_stagingCheckCompleted
            ?(_stagingReady?"Folder checked; reusable.":"Folder checked; not found.")
            :"Folder not checked. Choose Check folder to inspect it read-only.";
        WizardFeedback.Text="Optional folder preparation. Nothing has been checked or created by opening this page.";
        FocusAndReveal(ServerStaging);
    }
    private string? _observedEndpoint;
    private bool _advancedServerOpen;
    private bool _fingerprintPanelOpen;
    private bool _hostKeyChanged;
    private bool _launcherUpdateBusy;
    private string _nativeUpdatePhase="Checking launcher update…";
    private bool _componentDownloadBusy;
    private bool ComponentTransferBusy=>_componentDownloadBusy||_stagePackageBusy||_historicalMetadataBusy;
    // The latest explicit/startup feed request alone may update live UI.
    // A delayed startup response cannot overwrite a newer owner check.
    private long _releaseCheckEpoch;
    // Hosted original WPF fixture only; production always inspects its
    // exact current installed EXE. Never substitute an owner machine path.
    private string? _r214QaInstalledExe;
    private string NativeUpdateInstalledExe=>
        _r214QaInstalledExe??Environment.ProcessPath??string.Empty;
    private bool _streamingRestartBusy;
    private bool _streamingRegistrationBusy;
    private bool StreamingMutationBusy=>_streamingRegistrationBusy||_streamingRestartBusy;
    private bool ManagementActionBusy=>_serviceActionBusy||_playerActionBusy;
    private bool ManagementLifecycleBlocked=>_launcherUpdateBusy||StreamingMutationBusy;
    private readonly Dictionary<string,StreamingHostDiscovery.Snapshot> _streamingSnapshots=
        new(StringComparer.OrdinalIgnoreCase);
    // Last one-time UAC/host-restart result belongs to its ORIGINAL provider,
    // never to whichever ComboBox item the owner views when a helper finishes.
    private readonly Dictionary<string,string> _streamingRegistrationOutcomes=
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string,string> _streamingRestartOutcomes=
        new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _streamingCustomReviewOnly=
        new(StringComparer.OrdinalIgnoreCase);
    private bool _workbenchFullscreen;
    private WindowState _windowBeforeFullscreen = WindowState.Maximized;
    private int _assetPage;
    private ReleaseAsset[] _assetFiltered = Array.Empty<ReleaseAsset>();
    private const int AssetPageSize = 4;
    private CopyChoice[] _savedCopyChoices = Array.Empty<CopyChoice>();
    private int _savedCopyPage;
    private const int SavedCopyPageSize = 3;
    private StorageChoice[] _destinationChoices = Array.Empty<StorageChoice>();
    private int _destinationPage;
    private const int DestinationPageSize = 1;
    private NativeLauncherUpdate? _latestNativeUpdate;

    public MainWindow() : this(false) { }

    internal MainWindow(bool skipStartup)
    {
        if(!skipStartup)_provisionedServiceBoundary=new(Path.Combine(LocalSettings.Home,"service-ownership"));
        InitializeComponent();
        InitializeControllerNavigation(skipStartup);
        InitializeTouchEntry();
        InitializeCompactWorkspaces();
        InitializeRp6Readability(skipStartup);
        SettingsVersionLabel.Text=LauncherRuntimeChannel.IsRp6PortableQa
            ?LauncherRuntimeChannel.ChannelLabel+" — side-by-side, isolated settings, no self-updates"
            :"Native launcher version: "+LauncherConstants.AppVersion;
        if(LauncherRuntimeChannel.IsRp6PortableQa)
            Title="WoW Retail Single-Player — R208 RP6 PORTABLE QA (no installation)";
        OriginalPath.Text = _settings.OriginalRetailRoot;
        CopyDestination.Text = _settings.CopiesDirectory;
        CacheFolder.Text = _settings.CacheDirectory;
        RefreshCacheFolderStatus();
        ServerHost.Text = _settings.ServerHost;
        ServerUser.Text = _settings.ServerSshUser;
        ServerPort.Text = _settings.ServerSshPort.ToString();
        ServerKeyPath.Text = _settings.ServerSshKeyPath;
        ServerFingerprint.Text = _settings.ServerHostKeySha256;
        ServerStaging.Text = string.IsNullOrWhiteSpace(_settings.ServerRemoteDirectory)
            ? "wowrs-staged" : _settings.ServerRemoteDirectory;
        ServerPlatform.SelectedIndex = _settings.ServerPlatform == "Windows" ? 1 : 0;
        DownloadPlatform.SelectedIndex = 0;
        ServerService.SelectedIndex = 0;
        InitializeServerWizard();
        UpdateWorkbenchNavigation();
        LocalServerPath.Text = string.IsNullOrWhiteSpace(_settings.LocalServerDirectory)
            ? Path.Combine(LocalSettings.Home, "servers") : _settings.LocalServerDirectory;
        BackupFolder.Text = string.IsNullOrWhiteSpace(_settings.BackupDirectory)
            ? Path.Combine(LocalSettings.Home, "backups") : _settings.BackupDirectory;
        RefreshPlayerFormReadiness();
        InitializeRp6OwnerHandoff();
        // Keep owner-accessible Check for launcher updates available even before
        // the first network check, including when a previous check failed.
        RefreshNativeUpdateActionButtons();
        if (!skipStartup) Loaded += async (_,_) => await FirstLaunchAsync();
        Closing += (_,e) =>
        {
            if(skipStartup) return;
            if (_copyCancellation!=null)
            {
                if (ConfirmApproval(
                    "A client copy is in progress. Stop and keep its resumable files?",
                    "Preserve your progress", MessageBoxButton.YesNo, MessageBoxImage.Question)
                    != MessageBoxResult.Yes)
                {
                    e.Cancel = true; return;
                }
                _copyCancellation.Cancel();
            }
            SaveSettings();
        };
    }

    private static readonly string[] WorkbenchTitles={
        "Overview","My client","Releases & updates","Server & SSH",
        "SSH console","Backups & restore","Player accounts","Settings & source"};
    private static readonly string[] WorkbenchDescriptions={
        "One view of your saved game, readiness and recommended actions",
        "Discover, verify and select client versions without duplicating them",
        "Find SHA-256 verified binaries and manage launcher updates",
        "Connect your private host with pinned SSH identity",
        "Use an authenticated, pinned-key SSH terminal without leaving the launcher",
        "Preserve your game server and restore only into a new folder",
        "Manage local or protected remote TrinityCore accounts",
        "Review version, source code and security settings"};

    private void NavigateWorkbench(object sender,RoutedEventArgs e)
    {
        if(sender is Button button && int.TryParse(button.Tag?.ToString(),out var target)
           && target>=0 && target<MainTabs.Items.Count)
        {
            if(target==4)
            {
                OpenSshConsole(sender,e);
                return;
            }
            if(target==2)ResetServerReleaseContext(); // Explicit general Downloads navigation
            MainTabs.SelectedIndex=target;
        }
    }
    private void UpdateWorkbenchNavigation()
    {
        if(MainTabs is null || WorkspaceTitle is null || NavOverview is null) return;
        var index=Math.Clamp(MainTabs.SelectedIndex,0,WorkbenchTitles.Length-1);
        WorkspaceTitle.Text=WorkbenchTitles[index];
        WorkspaceSubtitle.Text=WorkbenchDescriptions[index];
        if(_serverReleaseContext&&MainTabs.SelectedItem==ReleasesTab)
        {
            WorkspaceTitle.Text="Server installer";
            WorkspaceSubtitle.Text="Check availability or return to existing installation discovery";
        }
        NavTools.Background=index>=4
            ? new SolidColorBrush(Color.FromRgb(221,187,120)):Brushes.Transparent;
        NavTools.Foreground=index>=4
            ? new SolidColorBrush(Color.FromRgb(20,32,46))
            : (Brush)Application.Current.Resources["Foreground"];
        var buttons=new[]{NavOverview,NavClient,NavReleases,NavServers,NavConsole,NavBackups,NavPlayers,NavSettings};
        for(var i=0;i<buttons.Length;i++)
        {
            buttons[i].Background=i==index?new SolidColorBrush(Color.FromRgb(221,187,120)):
                Brushes.Transparent;
            buttons[i].Foreground=i==index?new SolidColorBrush(Color.FromRgb(20,32,46)):
                (Brush)Application.Current.Resources["Foreground"];
        }
    }
    private void ShowMenu(Button button)
    {
        if(button.ContextMenu is not { } menu) return;
        menu.PlacementTarget=button;
        menu.Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom;
        _controllerMenu=menu;
        menu.IsOpen=true;
    }
    private void OpenToolsMenu(object sender,RoutedEventArgs e)=>ShowMenu(NavTools);

    // Player-facing single-window task finder; opening/searching is read-only.
    private void OpenTaskHub(object sender,RoutedEventArgs e)
    {
        AllTasksOverlay.Visibility=Visibility.Visible;
        HubSearchBox.Text=string.Empty;
        UpdateTaskHubResults();
        HubSearchBox.Focus();
        Keyboard.Focus(HubSearchBox);
    }

    private void CloseTaskHub(object sender,RoutedEventArgs e)
    {
        AllTasksOverlay.Visibility=Visibility.Collapsed;
        AllTasksButton.Focus();
        _controllerFocusedButton=AllTasksButton;
        _controllerFocusedControl=AllTasksButton;
        // A task hub is an overlay, not a new navigation-history entry.
        // Restore the last safe workspace control if still available.
        RestoreWorkspaceFocus(MainTabs.SelectedIndex);
    }

    private void HubSearchChanged(object sender,TextChangedEventArgs e)
    {
        if(HubTaskItems is not null && HubResultCount is not null)
            UpdateTaskHubResults();
    }

    private void UpdateTaskHubResults()
    {
        var filtered=LauncherTaskCatalog.Search(HubSearchBox.Text);
        HubTaskItems.ItemsSource=filtered;
        HubResultCount.Text=filtered.Count==1
            ? "1 matching task" : filtered.Count+" matching tasks";
        HubEmptyMessage.Visibility=filtered.Count==0
            ? Visibility.Visible:Visibility.Collapsed;
    }

    private void HubSearchKeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape)
        {
            CloseTaskHub(sender,new RoutedEventArgs());
            e.Handled=true;
        }
        else if(e.Key==Key.Enter)
        {
            var match=LauncherTaskCatalog.Search(HubSearchBox.Text).FirstOrDefault();
            if(match is not null) NavigateToHubTask(match.Id);
            e.Handled=true;
        }
    }

    private void ChooseHubTask(object sender,RoutedEventArgs e)
    {
        if(sender is Button button && button.Tag is string id)
            NavigateToHubTask(id);
    }

    private void NavigateToHubTask(string id)
    {
        var task=LauncherTaskCatalog.Find(id);
        if(task is null) return;
        AllTasksOverlay.Visibility=Visibility.Collapsed;

        // Only navigate to existing UI; each workspace retains its secure
        // checks, confirmation dialogs, and explicit player action.
        if(task.PageIndex==4)
        {
            // Console opening may fail its pinned-SSH prerequisites. Preserve
            // that real diagnostic instead of falsely reporting success.
            OpenSshConsole(this,new RoutedEventArgs());
            return;
        }
        if(task.Id=="services")
        {
            OpenServerManagement(this,new RoutedEventArgs());
            return;
        }
        if(task.Id=="accounts")
        {
            OpenPlayers(this,new RoutedEventArgs());
            return;
        }
        if(task.Id=="account-list")
        {
            OpenPlayerListReview();
            return;
        }
        if(task.Id=="server")
        {
            OpenQuickServer(this,new RoutedEventArgs());
            return;
        }
        MainTabs.SelectedIndex=task.PageIndex;
        Status("Opened "+task.Title+". Choose the next action in this workspace.");
    }

    internal void OpenTaskHubForQa() => OpenTaskHub(this,new RoutedEventArgs());
    internal void SearchTaskHubForQa(string term) => HubSearchBox.Text=term;
    internal void CloseTaskHubForQa() => CloseTaskHub(this,new RoutedEventArgs());

    // Hosted fixture activates the actual generated hub Button using the
    // normal controller path, not a synthetic service or account operation.
    internal bool ActivateHubTaskForQa(string id)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R228 hosted WPF only.");
        var button=WalkInteractiveControls(AllTasksOverlay).OfType<Button>()
            .FirstOrDefault(b=>b.Tag as string==id&&IsUsableControllerButton(b));
        if(button is null)return false;
        FocusAndReveal(button);
        ApplyControllerAction(LauncherPadAction.Activate);
        return AllTasksOverlay.Visibility==Visibility.Collapsed;
    }

    private void OpenContextActionMenu(object sender,RoutedEventArgs e)
    {
        if(sender is Button button) ShowMenu(button);
    }
    private void OpenSettings(object sender,RoutedEventArgs e)=>MainTabs.SelectedItem=SettingsTab;

    // Read-only navigation. The second explicit A/tap is required to
    // invoke any existing registration, recheck or file-picker handler.
    private void OpenQuickStreaming(object sender,RoutedEventArgs e)
    {
        MainTabs.SelectedItem=SettingsTab;
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=SettingsTab
                ||AllTasksOverlay.Visibility==Visibility.Visible)return;
            var target=StreamingSetupFocusTarget();
            if(target.IsVisible&&target.IsEnabled)FocusAndReveal(target);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private Control StreamingSetupFocusTarget()
    {
        var provider=SelectedStreamingProvider;
        _streamingSnapshots.TryGetValue(provider,out var state);
        if(LauncherRuntimeChannel.IsRp6PortableQa||_launcherUpdateBusy
            ||StreamingMutationBusy||ManagementActionBusy
            ||_streamingCustomReviewOnly.Contains(provider)
            ||state is null||state.Provider!=provider)
            return RecheckStreamingEntriesButton;
        if(state.State=="Missing"&&RegisterStreamingButton.IsEnabled)
            return RegisterStreamingButton;
        if(state.State=="NotFound"||state.State=="Unavailable")
            return BrowseStreamingAppListButton;
        return RecheckStreamingEntriesButton;
    }

    private void RefreshOverviewStreamingShortcut()
    {
        if(OverviewStreamingShortcut is null||StreamingProvider is null)return;
        var provider=SelectedStreamingProvider;
        _streamingSnapshots.TryGetValue(provider,out var state);
        var custom=_streamingCustomReviewOnly.Contains(provider);
        OverviewStreamingShortcut.Content=custom
            ?"Review "+provider+" defaults"
            :state?.State switch
            {
                "Missing"=>"Register "+provider+" entry",
                "Current"=>"Review "+provider+" entry",
                "NotFound" or "Unavailable"=>"Find "+provider+" app list",
                "Stale" or "Duplicates" or "PathConflict"=>"Review "+provider+" conflict",
                _=>"Set up "+provider
            };
        OverviewStreamingShortcut.ToolTip="Open "+provider+
            " setup. Focus the next safe control only; no provider action starts.";
        if(LauncherRuntimeChannel.IsRp6PortableQa||_launcherUpdateBusy
            ||StreamingMutationBusy||ManagementActionBusy)
            OverviewStreamingShortcut.Content="Review "+provider+" setup";
    }
    private void OpenConnectionSettings(object sender,RoutedEventArgs e)
    {
        SetWizardStep(0);
        MainTabs.SelectedItem=ServersTab;
    }
    private void PerformRecommendedServerAction(object sender,RoutedEventArgs e)
    {
        if(!_serverSessionVerified)
        {
            WizardFeedback.Text="Verify SSH before preparing or managing the server.";
            return;
        }
        if(_serverInventory?.ManagedServiceDetected==true)
            OpenServerManagement(sender,e);
        else PrepareServerWorkspace(sender,e);
    }
    private void UpdateServerRecommendation()
    {
        PrepareWorkspaceButton.Content=_serverInventory?.ManagedServiceDetected==true
            ? "Review installed services"
            : "Prepare private staging";
        PrepareWorkspaceButton.IsEnabled=_serverSessionVerified && !_serverInventoryBusy;
    }

    private void OpenBackups(object sender,RoutedEventArgs e)=>MainTabs.SelectedItem=BackupsTab;
    private void OpenPlayers(object sender,RoutedEventArgs e)
    {
        if(_playerActionBusy)
        {
            Status("Finish the current player request before reviewing another account.");
            return;
        }
        OpenQuickPlayers(sender,e);
    }

    private void ToggleFullScreen(object sender,RoutedEventArgs e)
    {
        if(!_workbenchFullscreen)
        {
            _windowBeforeFullscreen=WindowState;
            WindowState=WindowState.Normal;
            WindowStyle=WindowStyle.None;
            WindowState=WindowState.Maximized;
            _workbenchFullscreen=true;
        }
        else
        {
            WindowState=WindowState.Normal;
            WindowStyle=WindowStyle.SingleBorderWindow;
            WindowState=_windowBeforeFullscreen;
            _workbenchFullscreen=false;
        }
        RefreshRp6Toolbar();
    }
    // The same native focus/navigation route is used by real keyboard input
    // and hosted WPF QA. A shortcut never sends SSH, SOAP or a service command.
    private bool ProcessWorkbenchShortcut(Key key, ModifierKeys modifiers,bool editingText)
    {
        if(_nativeEntryOverlay is not null)
        {
            if(key==Key.Escape)CloseNativeEntry(false);
            return true; // Never navigate or submit behind the entry overlay.
        }
        if(key==Key.K && modifiers==ModifierKeys.Control)
        {
            if(AllTasksOverlay.Visibility==Visibility.Visible)
                CloseTaskHub(this,new RoutedEventArgs());
            else OpenTaskHub(this,new RoutedEventArgs());
            return true;
        }
        if(key==Key.Escape && AllTasksOverlay.Visibility==Visibility.Visible)
        {
            CloseTaskHub(this,new RoutedEventArgs());
            return true;
        }
        if(key==Key.F11 || key==Key.Escape && _workbenchFullscreen)
        {
            ToggleFullScreen(this,new RoutedEventArgs());
            return true;
        }
        // Never navigate behind an open task hub. Esc/Control+K closes it.
        if(AllTasksOverlay.Visibility==Visibility.Visible)return false;
        if(key==Key.Left && modifiers==ModifierKeys.Alt
           || key==Key.Escape && modifiers==ModifierKeys.None && !editingText)
        {
            ApplyControllerAction(LauncherPadAction.Back);
            return true;
        }
        if(!editingText && modifiers==ModifierKeys.Control && key is Key.D1 or Key.NumPad1)
        {
            OpenQuickServer(this,new RoutedEventArgs()); // focus-only
            return true;
        }
        if(!editingText && modifiers==ModifierKeys.Control && key is Key.D2 or Key.NumPad2)
        {
            OpenQuickPlayers(this,new RoutedEventArgs()); // focus-only
            return true;
        }
        if(!editingText && modifiers==ModifierKeys.Control && key is Key.D3 or Key.NumPad3)
        {
            OpenQuickStreaming(this,new RoutedEventArgs()); // focus-only
            return true;
        }
        return false;
    }

    private void MainWindowKeyDown(object sender,KeyEventArgs e)
    {
        // WPF reports Alt+Left as Key.System with a SystemKey of Left.
        var key=e.Key==Key.System?e.SystemKey:e.Key;
        if(ProcessWorkbenchShortcut(key,Keyboard.Modifiers,
            Keyboard.FocusedElement is TextBox or PasswordBox))
            e.Handled=true;
    }

    internal bool WorkbenchShortcutForQa(Key key,ModifierKeys modifiers,
        bool editingText=false)=>ProcessWorkbenchShortcut(key,modifiers,editingText);

    private static string GiB(long bytes) => $"{bytes/(1024.0*1024*1024):N1} GiB";
    private void Status(string line) { FooterStatus.Text=line; }
    private static string Platform(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Windows";
    private void Fail(string title,Exception ex)
    {
        Status(title+": "+ex.Message);
        ShowLauncherNotice(ex.Message,title,MessageBoxButton.OK,MessageBoxImage.Warning);
    }

    // Information only; the 13 privileged Yes/No operations use ConfirmApproval.
    private MessageBoxResult ShowLauncherNotice(string message)
        =>LauncherNoticeDialog.Show(this,message,"Launcher information");

    private MessageBoxResult ShowLauncherNotice(string message,string heading,
        MessageBoxButton buttons,MessageBoxImage image)
    {
        if(buttons!=MessageBoxButton.OK)
            throw new InvalidOperationException("Not a read-only information dialog.");
        return LauncherNoticeDialog.Show(this,message,heading);
    }

    private MessageBoxResult ConfirmApproval(string question,string heading,
        MessageBoxButton buttons,MessageBoxImage image)
    {
        if(buttons!=MessageBoxButton.YesNo)
            throw new InvalidOperationException("Unsupported native approval type.");
        return LauncherApprovalDialog.Ask(this,question,heading);
    }

    // RP6 Settings is a one-provider-at-a-time view. Rendering is read-only
    // and is independent of the last asynchronous UAC helper's origin.
    private string SelectedStreamingProvider=>
        (StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
    private bool IsSelectedStreamingProvider(string provider)=>
        SelectedStreamingProvider.Equals(provider,StringComparison.OrdinalIgnoreCase);

    private void PresentSelectedStreamingDiscoveryStatus()
    {
        if(StreamingDiscoveryStatus is null || StreamingProvider is null)return;
        var provider=SelectedStreamingProvider;
        _streamingSnapshots.TryGetValue(provider,out var state);
        _streamingRegistrationOutcomes.TryGetValue(provider,out var result);
        StreamingDiscoveryStatus.Text=StreamingProviderPresentation.Describe(
            provider,state,_streamingCustomReviewOnly.Contains(provider),result);
        if(_launcherUpdateBusy)
            StreamingDiscoveryStatus.Text="Finish the built-in launcher update check or install before changing streaming entries. "
                +StreamingDiscoveryStatus.Text;
        else if(ManagementActionBusy)
            StreamingDiscoveryStatus.Text="Finish the current server or player request before changing streaming entries. "
                +StreamingDiscoveryStatus.Text;
    }

    private void RecordStreamingRegistrationOutcome(string provider,string message)
    {
        _streamingRegistrationOutcomes[provider]=message;
        if(IsSelectedStreamingProvider(provider))
            PresentSelectedStreamingDiscoveryStatus();
    }

    private void RecordStreamingRestartOutcome(string provider,string message)
    {
        _streamingRestartOutcomes[provider]=message;
        if(IsSelectedStreamingProvider(provider))
            RefreshStreamingRestartAvailability();
    }

    private void BrowseStreamingAppList(object sender,RoutedEventArgs e)
    {
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()
            ??"Sunshine";
        var dialog=new OpenFileDialog
        {
            Title="Read existing "+provider+" apps.json (no changes)",
            Filter="Streaming app list (apps.json)|apps.json",FileName="apps.json",
            CheckFileExists=true,CheckPathExists=true,Multiselect=false,
            RestoreDirectory=true
        };
        if(dialog.ShowDialog(this)!=true)return;
        var result=StreamingHostDiscovery.ScanSelected(provider,dialog.FileName,
            Environment.ProcessPath??string.Empty);
        // Selecting a non-default apps.json is a read-only inspection, never
        // implicit permission to write an unrelated default provider config.
        _streamingSnapshots[provider]=result;
        _streamingCustomReviewOnly.Add(provider);
        PresentSelectedStreamingDiscoveryStatus();
        RefreshStreamingRegistrationAvailability();
        RefreshPortableOwnerHandoff(result);
        Status("Selected streaming app list inspected read-only; no provider changes.");
    }

    private void StreamingProviderChanged(object sender,SelectionChangedEventArgs e)
    {
        if(RegisterStreamingButton is null || StreamingProvider is null) return;
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        RegisterStreamingButton.Content=LauncherRuntimeChannel.IsRp6PortableQa
            ?"Portable QA: register only manually after owner approval"
            :"Register WoW launcher in "+provider+" (Windows UAC)";
        RefreshStreamingRegistrationAvailability();
        PresentSelectedStreamingDiscoveryStatus();
        RefreshPortableOwnerHandoff(null);
        RefreshStreamingRestartAvailability();
    }

    private void RefreshStreamingRegistrationAvailability()
    {
        if(RegisterStreamingButton is null || StreamingProvider is null)return;
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        _streamingSnapshots.TryGetValue(provider,out var state);
        // A missing and readable default app list is the ONLY state where
        // asking for one new UAC registration makes sense. NotFound, invalid,
        // uninspected, stale and alternate-title entries are never actionable.
        RegisterStreamingButton.IsEnabled=StreamingUiSafety.CanRegister(
            state?.State, !_streamingCustomReviewOnly.Contains(provider),
            _streamingRegistrationBusy,_streamingRestartBusy,
            LauncherRuntimeChannel.IsRp6PortableQa,_launcherUpdateBusy)
            && !ManagementActionBusy;
        RefreshOverviewStreamingShortcut();
    }

    private void InitializeRp6OwnerHandoff()
    {
        if(PortableOwnerGuidance is null || RegisterStreamingButton is null)return;
        PortableOwnerGuidance.Visibility=LauncherRuntimeChannel.IsRp6PortableQa
            ?Visibility.Visible:Visibility.Collapsed;
        RefreshPortableOwnerHandoff(null);
        if(LauncherRuntimeChannel.IsRp6PortableQa)
        {
            RegisterStreamingButton.Content=
                "Portable QA: register only manually after owner approval";
            RegisterStreamingButton.IsEnabled=false;
        }
    }

    private void RefreshPortableOwnerHandoff(StreamingHostDiscovery.Snapshot? snapshot)
    {
        if(PortableOwnerGuidance is null || !LauncherRuntimeChannel.IsRp6PortableQa)
            return;
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        var plan=LauncherR208Rp6OwnerPlan.Review(provider,snapshot);
        PortableOwnerGuidance.Text=plan.Guidance;
    }

    // Hosted original WPF fixture only. Do not inspect real provider paths.
    internal void SetSyntheticStreamingOwnerHandoffForQa(
        StreamingHostDiscovery.Snapshot snapshot)
    {
        RefreshPortableOwnerHandoff(snapshot);
        StreamingDiscoveryStatus.Text=LauncherR208Rp6OwnerPlan.Review(
            snapshot.Provider,snapshot).Decision;
    }
    // Hosted, synthetic-only original WPF acceptance. Production uses
    // ScanDefaults/ScanSelected; never write, restart, or change live apps.
    internal void PresentSyntheticStreamingReviewForQa(
        StreamingHostDiscovery.Snapshot snapshot,bool custom=false)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Synthetic streaming fixture is hosted-only.");
        _streamingSnapshots[snapshot.Provider]=snapshot;
        if(custom)_streamingCustomReviewOnly.Add(snapshot.Provider);
        else _streamingCustomReviewOnly.Remove(snapshot.Provider);
        StreamingProvider.SelectedIndex=snapshot.Provider=="Sunshine"?1:0;
        PresentSelectedStreamingDiscoveryStatus();
        RefreshStreamingRegistrationAvailability();
    }

    // Hosted original WPF fixture only. It simulates ASYNC completion without
    // launching UAC, touching an apps.json file, or restarting a service.
    internal void SetSyntheticProviderOutcomesForQa(string provider,
        string registration,string restart)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || provider is not ("Apollo" or "Sunshine"))
            throw new InvalidOperationException("R215 outcomes are hosted-only.");
        if(!string.IsNullOrEmpty(registration))
            RecordStreamingRegistrationOutcome(provider,registration);
        if(!string.IsNullOrEmpty(restart))
            RecordStreamingRestartOutcome(provider,restart);
    }

    internal void ApplySyntheticStreamingActionStateForQa(bool serviceReady)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("R213 original WPF fixture is hosted-only.");
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        RestartStreamingHostButton.IsEnabled=StreamingUiSafety.CanRestart(
            serviceReady,!_streamingCustomReviewOnly.Contains(provider),
            _streamingRegistrationBusy,_streamingRestartBusy,
            LauncherRuntimeChannel.IsRp6PortableQa,_launcherUpdateBusy)
            && !ManagementActionBusy;
        RefreshStreamingRegistrationAvailability();
    }

    internal void SetSyntheticStreamingRestartBusyForQa(bool busy)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("R213 busy-state fixture is hosted-only.");
        _streamingRestartBusy=busy;
        RefreshStreamingRegistrationAvailability();
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
        // Production rechecks verified Windows service separately; the
        // fixture caller sets synthetic readiness explicitly, never restarts.
    }

    internal void SetSyntheticStreamingRegistrationBusyForQa(bool busy)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Synthetic streaming busy fixture is hosted-only.");
        _streamingRegistrationBusy=busy;
        RefreshStreamingRegistrationAvailability();
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
    }

    // Same button/status refresh for the real update and hosted fixture.
    // The test can supply synthetic service readiness, never start a helper.
    private void RefreshStreamingDuringNativeUpdate()
    {
        RefreshStreamingRegistrationAvailability();
        PresentSelectedStreamingDiscoveryStatus();
        RefreshStreamingRestartAvailability();
    }

    internal void SetSyntheticLauncherUpdateBusyForQa(bool busy)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R220 hosted WPF only.");
        _launcherUpdateBusy=busy;
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
        RefreshStreamingDuringNativeUpdate();
    }

    // A changed state after the owner has read a Yes/No approval must be
    // explained under its ORIGINAL provider, never another selected host.
    // These are UI observations, not elevated registration/restart operations.
    private void PresentRegistrationApprovalRefusal(string provider,string guidance)
    {
        RecordStreamingRegistrationOutcome(provider,provider+": "+guidance);
        RefreshStreamingRegistrationAvailability();
    }

    private void PresentRestartApprovalRefusal(string provider,string guidance)
    {
        RecordStreamingRestartOutcome(provider,provider+": "+guidance);
        RefreshStreamingRegistrationAvailability();
        RefreshStreamingRestartAvailability();
    }

    // Hosted original WPF only: exercise the exact real post-modal refusal
    // presenter without Windows UAC, actual provider services or apps.json.
    internal bool PresentSyntheticStreamingApprovalRecheckForQa(
        string provider,bool restart,string firstState,string afterState,
        bool custom=false,bool sameProvider=true)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null
            ||provider is not ("Apollo" or "Sunshine"))
            throw new InvalidOperationException("R218 original hosted WPF only.");
        var result=restart
            ?StreamingApprovalRecheck.Restart(
                new StreamingHostRestart.Check(firstState,"Hosted first approval snapshot."),
                new StreamingHostRestart.Check(afterState,"Hosted recheck."),
                !custom,sameProvider)
            :StreamingApprovalRecheck.Registration(
                new StreamingRegistration.Review(firstState,"Hosted first approval snapshot."),
                new StreamingRegistration.Review(afterState,"Hosted recheck."),
                !custom,sameProvider);
        if(!result.Allowed)
        {
            if(restart)PresentRestartApprovalRefusal(provider,result.Guidance);
            else PresentRegistrationApprovalRefusal(provider,result.Guidance);
        }
        return result.Allowed;
    }

    private void CheckStreamingEntries(object sender,RoutedEventArgs e)
    {
        // Detect at launch and refresh; never register without explicit approval.
        var executable=Environment.ProcessPath??string.Empty;
        var programFiles=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var results=StreamingHostDiscovery.ScanDefaults(programFiles,executable);
        _streamingCustomReviewOnly.Clear();
        foreach(var result in results)_streamingSnapshots[result.Provider]=result;
        // Refresh both default snapshots, but render ONLY the selected host.
        // On RP6, a stale Apollo result beneath Sunshine buttons is unsafe.
        PresentSelectedStreamingDiscoveryStatus();
        RefreshStreamingRegistrationAvailability();
        RefreshPortableOwnerHandoff(results.FirstOrDefault(x=>x.Provider==
            ((StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo")));
        RefreshStreamingRestartAvailability();
        Status("Streaming entry check complete (read-only; no provider changes).");
    }

    private async void RegisterStreamingEntry(object sender,RoutedEventArgs e)
    {
        if(LauncherRuntimeChannel.IsRp6PortableQa)
        {
            ShowLauncherNotice("RP6 portable QA cannot install or change streaming registrations. "
                +"After separate approval, add a separate QA app entry manually in Apollo/Sunshine. "
                +"Preserve the installed launcher and existing apps.",
                "Portable QA is isolated",MessageBoxButton.OK,MessageBoxImage.Information);
            return;
        }
        if(_streamingRegistrationBusy||_streamingRestartBusy)return;
        if(_launcherUpdateBusy)
        {
            Status("Finish the built-in launcher update before registering a streaming entry.");
            return;
        }
        if(ManagementActionBusy)
        {
            Status("Finish the current server or player request before registering a streaming entry.");
            return;
        }
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        if(_streamingCustomReviewOnly.Contains(provider))
        {
            StreamingDiscoveryStatus.Text=provider+": custom apps.json was inspected read-only. Recheck the default host entry before any registration; no UAC request.";
            return;
        }
        var executable=Environment.ProcessPath??string.Empty;
        var check=StreamingRegistration.Inspect(provider,executable);
        if(check.Decision=="AlreadyCurrent")
        {
            StreamingDiscoveryStatus.Text=provider+" detected. WoW launcher is already registered to this executable.";
            return;
        }
        if(check.Decision!="Missing")
        {
            StreamingDiscoveryStatus.Text=provider+": "+check.Detail
                +" Resolve an existing, inaccessible or ambiguous entry using the provider UI.";
            return;
        }
        if(ConfirmApproval(
            "Add ONLY this launcher to "+provider+" for Artemis/Moonlight on RP6?\n\n"
            +"Launcher: "+Path.GetFileName(executable)+"\n"
            +"Config: "+StreamingRegistration.DefaultPath(provider)+"\n\n"
            +"Windows will ask for UAC approval. A dated original apps.json backup is saved. "
            +"Existing streaming apps and host settings are preserved. "
            +"The host may need a manual restart to refresh its app list.",
            "Approve streaming registration",MessageBoxButton.YesNo,MessageBoxImage.Question)
            !=MessageBoxResult.Yes) return;
        // The default apps.json may have changed while owner approval was
        // visible. The elevated original helper already checks independently,
        // but do not even request UAC for a stale/duplicate/unreadable state.
        if(_launcherUpdateBusy)
        {
            PresentRegistrationApprovalRefusal(provider,
                "Launcher update in progress. No Windows UAC requested.");
            return;
        }
        if(ManagementActionBusy)
        {
            PresentRegistrationApprovalRefusal(provider,
                "Server or player request in progress. No Windows UAC requested.");
            return;
        }
        var afterApproval=StreamingRegistration.Inspect(provider,executable);
        var preUac=StreamingApprovalRecheck.Registration(
            check,afterApproval,!_streamingCustomReviewOnly.Contains(provider),
            IsSelectedStreamingProvider(provider));
        if(!preUac.Allowed)
        {
            PresentRegistrationApprovalRefusal(provider,preUac.Guidance);
            return;
        }
        _streamingRegistrationBusy=true;
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
        RefreshStreamingRegistrationAvailability();
        RestartStreamingHostButton.IsEnabled=false;
        try
        {
            RecordStreamingRegistrationOutcome(provider,
                "Windows UAC is requesting permission for "+provider
                +". If the secure desktop is not visible over RP6, approve on LENOVO.");
            using var elevated=StreamingRegistration.StartElevated(provider);
            await elevated.WaitForExitAsync();
            var outcome=elevated.ExitCode;
            var verify=StreamingRegistration.Inspect(provider,executable);
            if((outcome==0 || outcome==10) && verify.Decision=="AlreadyCurrent")
            {
                RecordStreamingRegistrationOutcome(provider,
                    provider+": registration verified. "
                    +"The original app list was preserved with a backup. "
                    +"Use Apply & restart below to refresh the selected host, then reconnect on RP6.");
                if(IsSelectedStreamingProvider(provider))
                    Status(provider+" launcher registration verified; restart can now be applied here.");
                RefreshStreamingRestartAvailability();
            }
            else
                RecordStreamingRegistrationOutcome(provider,
                    provider+": registration not completed (result "
                    +outcome+"). "+verify.Detail
                    +" Existing settings were not intentionally overwritten.");
        }
        catch(System.ComponentModel.Win32Exception ex)
        {
            RecordStreamingRegistrationOutcome(provider,ex.NativeErrorCode==1223
                ?provider+": UAC cancelled. Existing host settings unchanged."
                :provider+": unable to launch elevated registration helper. "+ex.Message);
        }
        catch(Exception ex)
        {
            RecordStreamingRegistrationOutcome(provider,provider+": "+ex.Message);
        }
        finally
        {
            _streamingRegistrationBusy=false;
            RefreshNativeUpdateActionButtons();
            RefreshManagementReadiness();
            // Reinspect the default app lists without claiming the newly
            // selected provider was the target of an older UAC operation.
            CheckStreamingEntries(this,new RoutedEventArgs());
            PresentSelectedStreamingDiscoveryStatus();
        }
    }

    private void RefreshStreamingRestartAvailability()
    {
        if(RestartStreamingHostButton is null || StreamingRestartStatus is null
            || StreamingProvider is null) return;
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        var check=StreamingHostRestart.Inspect(provider,Environment.ProcessPath??string.Empty);
        RestartStreamingHostButton.Content="Apply & restart "+provider+" (Windows UAC)";
        RestartStreamingHostButton.IsEnabled=StreamingUiSafety.CanRestart(
            check.CanRestart,!_streamingCustomReviewOnly.Contains(provider),
            _streamingRegistrationBusy,_streamingRestartBusy,
            LauncherRuntimeChannel.IsRp6PortableQa,_launcherUpdateBusy)
            && !ManagementActionBusy;
        _streamingRestartOutcomes.TryGetValue(provider,out var prior);
        // A custom-file read-only review still needs to show the LAST
        // verified host restart result. Never hide prior owner feedback, but
        // the custom file cannot make a new service action eligible.
        StreamingRestartStatus.Text=(_launcherUpdateBusy
            ?"Finish the built-in launcher update before restarting a streaming host. "
            :ManagementActionBusy
            ?"Finish the current server or player request before restarting a streaming host. "
            :_streamingRegistrationBusy
            ?"Finish the current registration/UAC request before restarting. "
            :_streamingRestartBusy
                ?"Streaming host restart already in progress. "
                :(prior is null ?"" :prior+" ")
                 +(_streamingCustomReviewOnly.Contains(provider)
                    ?"Custom apps.json inspection is read-only. Recheck defaults before restart. "
                    :check.Guidance+" "))
            +"Restarting this service may disconnect RP6. Reconnect once it is running.";
    }

    private async void RestartStreamingHost(object sender,RoutedEventArgs e)
    {
        if(_streamingRestartBusy||_streamingRegistrationBusy)return;
        if(_launcherUpdateBusy)
        {
            Status("Finish the built-in launcher update before restarting a streaming host.");
            return;
        }
        if(ManagementActionBusy)
        {
            Status("Finish the current server or player request before restarting a streaming host.");
            return;
        }
        var provider=(StreamingProvider.SelectedItem as ComboBoxItem)?.Content?.ToString()??"Apollo";
        if(_streamingCustomReviewOnly.Contains(provider))
        {
            StreamingRestartStatus.Text="Custom provider inspection is read-only. Recheck default host entries before a separately approved restart.";
            return;
        }
        var current=StreamingHostRestart.Inspect(provider,Environment.ProcessPath??string.Empty);
        if(!current.CanRestart)
        {
            StreamingRestartStatus.Text=provider+": "+current.Guidance;
            RefreshStreamingRestartAvailability();
            return;
        }
        if(ConfirmApproval(
            "Apply the launcher entry by restarting ONLY "+provider+"?\n\n"
            +"Target Windows service: "+(provider=="Apollo"?"ApolloService":"SunshineService")+"\n\n"
            +"THIS WILL INTERRUPT ANY ACTIVE "+provider.ToUpperInvariant()
            +" STREAM, INCLUDING RP6 ARTEMIS/MOONLIGHT.\n"
            +"Reconnect on RP6 after the host is running again. Other providers, WoW clients, "
            +"DELL, and existing application entries will not be changed.\n\n"
            +"Windows UAC approval may require using the LENOVO screen.",
            "Confirm streaming host restart",MessageBoxButton.YesNo,MessageBoxImage.Warning)
            !=MessageBoxResult.Yes) return;
        // Do not request elevated service restart if the exact Apollo or
        // Sunshine service/launcher identity changed during the modal.
        if(_launcherUpdateBusy)
        {
            PresentRestartApprovalRefusal(provider,
                "Launcher update in progress. No Windows UAC restart requested.");
            return;
        }
        if(ManagementActionBusy)
        {
            PresentRestartApprovalRefusal(provider,
                "Server or player request in progress. No Windows UAC restart requested.");
            return;
        }
        var restartAfterApproval=StreamingHostRestart.Inspect(provider,
            Environment.ProcessPath??string.Empty);
        var preRestartUac=StreamingApprovalRecheck.Restart(
            current,restartAfterApproval,!_streamingCustomReviewOnly.Contains(provider),
            IsSelectedStreamingProvider(provider));
        if(!preRestartUac.Allowed)
        {
            PresentRestartApprovalRefusal(provider,preRestartUac.Guidance);
            return;
        }

        _streamingRestartBusy=true;
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
        RefreshStreamingRegistrationAvailability();
        RestartStreamingHostButton.IsEnabled=false;
        try
        {
            RecordStreamingRestartOutcome(provider,
                "Restart requested for "+provider
                +". UAC approval on LENOVO may be needed. RP6 will disconnect while the host restarts.");
            using var elevated=StreamingHostRestart.StartElevated(provider);
            await elevated.WaitForExitAsync();
            var code=elevated.ExitCode;
            var checkedHost=StreamingHostRestart.Inspect(provider,Environment.ProcessPath??string.Empty);
            if(code==0 && checkedHost.CanRestart)
            {
                RecordStreamingRestartOutcome(provider,provider
                    +" restarted and Windows service is running. Reconnect Artemis/Moonlight on RP6.");
                if(IsSelectedStreamingProvider(provider))
                    Status(provider+" service restarted successfully.");
            }
            else
            {
                RecordStreamingRestartOutcome(provider,
                    provider+" restart did not verify (result "+code+"). "
                    +checkedHost.Guidance+" Check Windows Services if the host remains stopped.");
                if(IsSelectedStreamingProvider(provider))
                    Status(provider+" restart not confirmed; no other services touched.");
            }
        }
        catch(System.ComponentModel.Win32Exception ex)
        {
            RecordStreamingRestartOutcome(provider,ex.NativeErrorCode==1223
                ?provider+": Windows UAC was cancelled. No host restart was initiated."
                :provider+": cannot launch elevated restart helper: "+ex.Message);
        }
        catch(Exception ex)
        {
            RecordStreamingRestartOutcome(provider,
                provider+": host restart could not be completed: "+ex.Message);
        }
        finally
        {
            _streamingRestartBusy=false;
            RefreshNativeUpdateActionButtons();
            RefreshManagementReadiness();
            RefreshStreamingRegistrationAvailability();
            // Re-evaluate the *currently selected* host, not a provider that
            // may have changed during the asynchronous elevated restart.
            RefreshStreamingRestartAvailability();
        }
    }
    private void SaveSettings()
    {
        _settings.OriginalRetailRoot=OriginalPath.Text.Trim();
        _settings.CopiesDirectory=CopyDestination.Text.Trim();
        _settings.SelectedClientCopy=_selectedCopy?.CopyRoot ?? _settings.SelectedClientCopy;
        _settings.ServerPlatform=Platform(ServerPlatform);
        _settings.ServerHost=ServerHost.Text.Trim();
        _settings.ServerSshUser=ServerUser.Text.Trim();
        _settings.ServerSshKeyPath=ServerKeyPath.Text.Trim();
        _settings.ServerHostKeySha256=ServerFingerprint.Text.Trim();
        _settings.ServerRemoteDirectory=ServerStaging.Text.Trim();
        _settings.ServerSshPort=int.TryParse(ServerPort.Text,out var port)?port:22;
        _settings.LocalServerDirectory=LocalServerPath.Text.Trim();
        _settings.BackupDirectory=BackupFolder.Text.Trim();
        _settings.Rp6ReadableMode=_rp6ReadableMode;
        LocalSettings.Save(_settings);
    }

    // One source of truth for the Overview next action and its navigation.
    // The safe server setup path must not depend on a verified game copy.
    private bool HasConfiguredSshServer()
    {
        return !string.IsNullOrWhiteSpace(ServerHost.Text)
            && !string.IsNullOrWhiteSpace(ServerUser.Text)
            && ServerFingerprint.Text.Trim().StartsWith("SHA256:",StringComparison.Ordinal)
            && int.TryParse(ServerPort.Text,out var port) && port is >0 and <=65535;
    }

    private SetupNextAction ResolveSetupNextAction()
    {
        var configured=HasConfiguredSshServer();
        var hasKey=configured && File.Exists(ServerKeyPath.Text.Trim());
        if(NeedsExistingServerDiscovery())
            return new("Find your server installation",
                "Connected. Server software is not confirmed. Find an existing installation or review installer availability; nothing will be installed automatically.",
                "Resume server setup",SetupDestination.Servers);
        return SetupNextStepPolicy.Resolve(
            _selectedCopy?.FullSha256Verified==true,
            configured,
            hasKey,
            _serverSessionVerified,
            _serverInspected,
            _serverSetupReviewed);
    }

    private void RefreshSetupGuide()
    {
        if (NextStepTitle==null) return;
        var hasCopy=_selectedCopy?.FullSha256Verified==true;
        var configured=HasConfiguredSshServer();
        var hasKey=configured && File.Exists(ServerKeyPath.Text.Trim());
        var compatible=hasCopy && _selectedCopy!.Version==LauncherConstants.PinnedServerClientBuild;
        var savedCopyUnavailable=!hasCopy && !string.IsNullOrWhiteSpace(_settings.SelectedClientCopy);
        CopyRecoveryPanel.Visibility=savedCopyUnavailable
            ? Visibility.Visible : Visibility.Collapsed;
        if (savedCopyUnavailable)
            CopyRecoveryText.Text="Your selected client copy is missing or its receipt is invalid. "
                +"Reconnect the drive and retry, or locate an exact verified version folder. "
                +"Another version will never be selected automatically.";
        OverviewClient.Text=hasCopy ? _selectedCopy!.Version+" (verified)" :
            savedCopyUnavailable ? "Selected copy unavailable — choose a verified version" : "Not yet preserved";
        OverviewServer.Text=!configured ? "Not configured" :
            !hasKey ? "Sign-in setup needed" :
            _serverSessionVerified ? "SSH connection checked" : "Configured; not tested";
        SetupClientStatus.Text=hasCopy
            ? "✓ Client: verified retail "+_selectedCopy!.Version+" — no new copy needed"
            : savedCopyUnavailable
                ? "⚠ Client: selected copy unavailable; reconnect the drive or select a verified copy"
                : "○ Client: find a retail installation or select an existing verified copy";
        SetupServerStatus.Text=_serverSessionVerified
            ? "✓ Server: SSH sign-in was verified in this session"
            : hasKey ? "○ Server: saved details found; test SSH sign-in"
            : configured ? "○ Server: finish secure SSH sign-in"
            : "○ Server: choose a Windows or Linux server";
        SetupCompatibilityStatus.Text=compatible
            ? "○ Compatibility: build number matches; a real game login is still required"
            : hasCopy
                ? "⚠ Compatibility: saved client "+_selectedCopy!.Version+
                    " differs from the current TrinityCore build "+LauncherConstants.PinnedServerClientBuild+". Server setup remains available; gameplay is not verified."
                : "○ Compatibility: will check after selecting your saved client";
        if(NeedsExistingServerDiscovery())
            OverviewServer.Text="Connected — server software not confirmed";
        RefreshServerSetupDashboard();
        var guidance=ResolveSetupNextAction();
        NextStepTitle.Text=guidance.Title;
        NextStepExplanation.Text=guidance.Explanation;
        NextStepButton.Content=guidance.ButtonText;
        RailNextAction.Text=guidance.Title;
        RefreshFirstRunTaskGuidance();
    }

    private void RefreshFirstRunTaskGuidance()
    {
        if(FirstRunTaskSummary is null || OverviewServerShortcut is null
            || OverviewPlayersShortcut is null || ServerHost is null
            || ServerUser is null || SoapUsername is null
            || SoapPassword is null || PlayerUsername is null
            || PlayerPassword is null || UseRemoteAccounts is null)return;
        var review=LauncherR201FirstRunTaskGuidance.Evaluate(
            ServerHost.Text,ServerUser.Text,CurrentServerMatchesVerifiedSession(),
            UseRemoteAccounts.IsChecked==true,
            !string.IsNullOrWhiteSpace(SoapUsername.Text),
            !string.IsNullOrWhiteSpace(SoapPassword.Password),
            !string.IsNullOrWhiteSpace(PlayerUsername.Text),
            System.Text.RegularExpressions.Regex.IsMatch(PlayerPassword.Password,
                @"^[a-zA-Z0-9!@#$%^&*_+=-]{8,64}$"),_playerActionBusy);
        var readiness=CurrentPlayerFormReview();
        var status=LauncherR204TaskDiagnosticPolicy.Evaluate(
            !string.IsNullOrWhiteSpace(ServerHost.Text),
            !string.IsNullOrWhiteSpace(ServerUser.Text),
            CurrentServerMatchesVerifiedSession(),UseRemoteAccounts.IsChecked==true,
            readiness.AdminReady,readiness.PlayerReady,_playerActionBusy);
        FirstRunTaskSummary.Text=status.Summary;
        FirstRunTaskSummary.ToolTip=review.Summary;
        FirstRunServerStep.Text=review.ServerNextStep;
        FirstRunPlayerStep.Text=review.PlayerNextStep;
        OverviewServerShortcut.Content=review.ServerButton;
        if(NeedsExistingServerDiscovery())
        {
            OverviewServerShortcut.Content="Resume server setup";
            FirstRunServerStep.Text="Connected. Server software not confirmed; inspect an existing folder or review installer availability.";
        }
        OverviewPlayersShortcut.Content=review.PlayerButton;
        OverviewPlayersShortcut.IsEnabled=review.SafeToReviewPlayers;
    }

    internal void RefreshFirstRunTasksForQa()=>RefreshFirstRunTaskGuidance();

    private void ContinueSetup(object sender,RoutedEventArgs e)
    {
        // Use the same policy as the visible button, including when a server
        // exists but no game copy has been selected or verified.
        var next=ResolveSetupNextAction();
        if (next.Destination==SetupDestination.MyClient)
        {
            MainTabs.SelectedItem=ClientTab;
            return;
        }

        MainTabs.SelectedItem=ServersTab;
        if(NeedsExistingServerDiscovery())
        {
            SetWizardStep(5);
            FocusAndReveal(WizardReadyCustomButton);
            return;
        }
        if (!HasConfiguredSshServer()
            || !File.Exists(ServerKeyPath.Text.Trim())
            || !_serverSessionVerified)
            return;
        SetWizardStep(_serverSetupReviewed?5:Math.Max(3,_wizardStep));
        if(_wizardStep==3 && !_serverInspected && !_serverInventoryBusy)
            _=InspectExistingServerAsync();
        else if(_wizardStep==4)
            _=CheckWizardStagingAsync();
    }

    private async void RescanSetup(object sender,RoutedEventArgs e)
    {
        RefreshCopiesInternal();
        try
        {
            if (!string.IsNullOrWhiteSpace(OriginalPath.Text) && Directory.Exists(OriginalPath.Text))
                await InspectAsync();
        }
        catch (Exception ex) { ClientInspectionLabel.Text="Client inspection: "+ex.Message; }
        RefreshSetupGuide();
        Status("Existing clients and saved settings checked.");
    }

    private async Task FirstLaunchAsync()
    {
        // Show local orphaned receipt status BEFORE any release lookup;
        // disconnected GitHub cannot hide an interrupted native update.
        RefreshNativeRecoveryDiagnostics();
        RefreshCopiesInternal();
        MainTabs.SelectedItem=OverviewTab;
        // Detect installed Apollo/Sunshine registration state without provider writes.
        CheckStreamingEntries(this,new RoutedEventArgs());
        // Start a read-only release check at launch, in parallel with local game inspection.
        // Never install any update or modify a server as a side effect of startup.
        var releaseCheck=RefreshReleaseListAsync(false);
        Status(_selectedCopy==null
            ? "Choose an existing retail client or verified copy."
            : "Your verified client has been recognized. Review the next step.");
        try
        {
            var known = _client.DiscoverOriginals();
            if (string.IsNullOrWhiteSpace(OriginalPath.Text) && known.Count==1)
                OriginalPath.Text=known[0];
            else if (known.Count>1 && string.IsNullOrWhiteSpace(OriginalPath.Text))
                ClientInspectionLabel.Text="Multiple existing retail installations found. Please browse to the one you own.";
            if (!string.IsNullOrWhiteSpace(OriginalPath.Text))
                await InspectAsync();
        }
        catch (Exception ex) { ClientInspectionLabel.Text=ex.Message; }
        await releaseCheck;
        RefreshSetupGuide();
    }

    private async Task InspectAsync()
    {
        var path=OriginalPath.Text.Trim();
        if (path.Length==0)
            throw new InvalidOperationException("Browse to your original World of Warcraft retail game folder.");
        ClientInspectionLabel.Text="Inspecting retail version, directories and size…";
        _inspection=await Task.Run(()=>_client.InspectOriginal(path));
        ClientInspectionLabel.Text=$"Retail {_inspection.Version} · {_inspection.FileCount:N0} files · {GiB(_inspection.TotalBytes)}"
            +(_inspection.Version==LauncherConstants.PinnedServerClientBuild
                ?" · Required build match":" · Not the required server build");
        var offers=await Task.Run(()=>_client.SuggestDestinations(_inspection));
        _destinationChoices=offers.Select(o=>new StorageChoice(o)).ToArray();
        _destinationPage=0;
        DisplayDestinationPage();
        if (string.IsNullOrWhiteSpace(CopyDestination.Text))
        {
            var best=offers.FirstOrDefault(x=>x.EnoughSpace);
            if (best!=null) CopyDestination.Text=best.Folder;
        }
        CheckSpaceInternal();
        RefreshSetupGuide();
        _settings.OriginalRetailRoot=path;
        SaveSettings();
    }

    private sealed class StorageChoice(StorageOffer offer)
    {
        public StorageOffer Offer {get;}=offer;
        public override string ToString() =>
            $"{offer.Folder} — free {GiB(offer.FreeBytes)} / required {GiB(offer.RequiredBytes)}"
            +(offer.EnoughSpace ? " · sufficient" : " · INSUFFICIENT")
            +(offer.SameDrive ? " · same drive as original" : " · different drive");
    }

    private sealed class CopyChoice(ClientCopyReceipt receipt)
    {
        public ClientCopyReceipt Receipt {get;}=receipt;
        public override string ToString() =>
            $"{receipt.Version} — {(receipt.FullSha256Verified ? "VERIFIED" : receipt.Phase)}"
            +(receipt.Version==LauncherConstants.PinnedServerClientBuild?" · REQUIRED BUILD":"")
            +$" · {receipt.VerifiedFiles:N0}/{receipt.TotalFiles:N0} files · {receipt.CopyRoot}";
    }

    private void CheckSpaceInternal()
    {
        if (_inspection==null) return;
        try
        {
            var check=_client.CheckSpace(_inspection,CopyDestination.Text);
            DiskInfo.Text=$"Game {GiB(_inspection.TotalBytes)} · Free {GiB(check.FreeBytes)} · "
                +$"Required {GiB(check.RequiredBytes)} (includes 5 GiB reserve). "
                +(check.EnoughSpace?"Ready to copy.":"INSUFFICIENT SPACE — choose another drive.")
                +(check.SameDrive?" Same drive as original (independent files; not disk-failure backup)."
                                  :" Different drive from original.");
            DiskInfo.Foreground=check.EnoughSpace
                ? (System.Windows.Media.Brush)FindResource("Green")
                : System.Windows.Media.Brushes.OrangeRed;
            var alreadySaved=_selectedCopy?.FullSha256Verified==true
                && _selectedCopy.Version==_inspection.Version
                && string.Equals(_selectedCopy.OriginalRoot,_inspection.OriginalRoot,StringComparison.OrdinalIgnoreCase);
            CreateCopyButton.IsEnabled=check.EnoughSpace && !alreadySaved && _copyCancellation==null;
            CreateCopyButton.Visibility=CreateCopyButton.IsEnabled
                ? Visibility.Visible:Visibility.Collapsed;
            if (alreadySaved)
                DiskInfo.Text+=" This retail version is already verified; use your saved copy instead of duplicating it.";
        }
        catch(Exception ex)
        {
            DiskInfo.Text="Destination refused: "+ex.Message;
            CreateCopyButton.IsEnabled=false;
            CreateCopyButton.Visibility=Visibility.Collapsed;
        }
    }

    private void DiscoverClient(object sender,RoutedEventArgs e) => _=DiscoverAsync();
    private async Task DiscoverAsync()
    {
        try
        {
            var roots=_client.DiscoverOriginals();
            if (roots.Count==0)
            {
                ClientInspectionLabel.Text="No default retail installation found. Click Browse original.";
                return;
            }
            if (roots.Count>1)
            {
                ClientInspectionLabel.Text="Several installations found: "+string.Join(" | ",roots)
                    +" — click Browse to select.";
                return;
            }
            OriginalPath.Text=roots[0];
            await InspectAsync();
        }
        catch (Exception ex) { Fail("Client discovery refused",ex); }
    }

    private async void BrowseOriginal(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog { Title="Select your existing World of Warcraft retail installation" };
        if (dialog.ShowDialog(this)!=true) return;
        OriginalPath.Text=dialog.FolderName;
        try { await InspectAsync(); }
        catch(Exception ex) { Fail("Retail client validation",ex); }
    }

    private void DestinationSelected(object sender,SelectionChangedEventArgs e)
    {
        if (DestinationList.SelectedItem is StorageChoice choice)
        {
            CopyDestination.Text=choice.Offer.Folder;
            CheckSpaceInternal();
        }
    }
    private void BrowseCopyDestination(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog { Title="Where should YOUR playable WoW copy be saved?" };
        if (dialog.ShowDialog(this)!=true) return;
        CopyDestination.Text=dialog.FolderName;
        CheckSpaceInternal();
    }
    private void CheckCopySpace(object sender,RoutedEventArgs e) => CheckSpaceInternal();

    private void RefreshCacheFolderStatus()
    {
        if (CacheFolderStatus==null) return;
        var proposed=CacheFolder.Text.Trim();
        if (string.IsNullOrWhiteSpace(proposed))
        {
            CacheFolderStatus.Text="Default protected local package staging is active. "
                +"Choose a folder to reuse verified component packages on another drive.";
            return;
        }
        try
        {
            var review=ClientCachePolicy.Inspect(proposed,0,
                OriginalPath.Text,_settings.SelectedClientCopy);
            var active=string.Equals(review.Directory,_settings.CacheDirectory,
                StringComparison.OrdinalIgnoreCase);
            CacheFolderStatus.Text=(active?"Active cache: ":"Not yet applied: ")
                +review.Directory+" · Free "+GiB(review.AvailableBytes)
                +" · 1 GiB safety reserve. No existing game files moved.";
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException
            or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            CacheFolderStatus.Text="Cache selection unavailable: "+ex.Message;
        }
    }

    private void BrowseCacheFolder(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog { Title="Select a local folder for verified download cache" };
        if (dialog.ShowDialog(this)!=true) return;
        var selected=dialog.FolderName;
        var root=Path.GetPathRoot(Path.GetFullPath(selected));
        // Browsing a drive root creates an APP-SCOPED cache folder on THAT drive.
        // Never assume a particular drive letter or silently use the root.
        CacheFolder.Text=selected.TrimEnd(Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar).Equals(
                root?.TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar),
                StringComparison.OrdinalIgnoreCase)
            ?Path.Combine(selected,"WoW-Retail-Singleplayer","Cache"):selected;
        RefreshCacheFolderStatus();
    }

    private void ApplyCacheFolder(object sender,RoutedEventArgs e)
    {
        if(_historicalMetadataBusy){CacheFolderStatus.Text="Pause the active CDN download before changing cache.";return;}
        try
        {
            var selected=CacheFolder.Text.Trim();
            // The explicit Apply action, not browsing or typing, permits
            // creating the namespaced cache directory and write probe.
            var privateRoot=ClientCachePolicy.PreparePrivateRoot(selected,0,
                OriginalPath.Text,_settings.SelectedClientCopy);
            _settings.CacheDirectory=Path.GetDirectoryName(privateRoot)!;
            LocalSettings.Save(_settings);
            CacheFolder.Text=_settings.CacheDirectory;
            RefreshCacheFolderStatus();
            Status("Shared download cache selected. Existing client files and packages were not moved.");
        }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException
            or ArgumentException or InvalidOperationException or NotSupportedException)
        {
            RefreshCacheFolderStatus();
            ShowLauncherNotice("Cache selection refused: "+ex.Message,
                "Cache storage unchanged",MessageBoxButton.OK,MessageBoxImage.Warning);
        }
    }

    private void RestoreDefaultCache(object sender,RoutedEventArgs e)
    {
        if(_historicalMetadataBusy){CacheFolderStatus.Text="Pause the active CDN download before changing cache.";return;}
        _settings.CacheDirectory="";
        LocalSettings.Save(_settings);
        CacheFolder.Text="";
        RefreshCacheFolderStatus();
        Status("Default protected package staging restored; old cache files were not deleted.");
    }

    private void RefreshCopiesInternal()
    {
        var entries=_client.DiscoverPreservedCopies(CopyDestination.Text,_settings.SelectedClientCopy);
        _savedCopyChoices=entries.Select(x=>new CopyChoice(x)).ToArray();
        var selectedIndex=Array.FindIndex(_savedCopyChoices, choice=>string.Equals(choice.Receipt.CopyRoot,
            _settings.SelectedClientCopy,StringComparison.OrdinalIgnoreCase));
        if(selectedIndex>=0)_savedCopyPage=selectedIndex/SavedCopyPageSize;
        DisplayCopyPage();
        ResumeCopyButton.Visibility=entries.Any(x=>!x.FullSha256Verified)
            ? Visibility.Visible:Visibility.Collapsed;
        // Do not silently downgrade/switch when an explicitly selected
        // game copy is missing or its verification receipt is no longer valid.
        var last=string.IsNullOrWhiteSpace(_settings.SelectedClientCopy)
            ? ClientVaultSelectionPolicy.ChooseRequired(entries,LauncherConstants.PinnedServerClientBuild)
            : ClientVaultSelectionPolicy.Choose(entries,_settings.SelectedClientCopy);
        _selectedCopy=last;
        if (last!=null)
        {
            if (string.IsNullOrWhiteSpace(CopyDestination.Text))
                CopyDestination.Text=Path.GetDirectoryName(last.CopyRoot)!;
            if (!string.Equals(_settings.SelectedClientCopy,last.CopyRoot,StringComparison.OrdinalIgnoreCase))
            {
                _settings.SelectedClientCopy=last.CopyRoot;
                SaveSettings();
            }
        }
        else if (!string.IsNullOrWhiteSpace(_settings.SelectedClientCopy))
        {
            ClientStatus.Text="Your previously selected copy is unavailable or no longer verified. "
                +"Reconnect its drive or explicitly choose another verified version. "
                +"No game files were changed.";
        }
        else
        {
            ClientStatus.Text="No verified copy of required build "+LauncherConstants.PinnedServerClientBuild
                +". Use Find required client build; other versions remain available for explicit selection.";
        }
        RefreshSetupGuide();
    }
    // Synthetic receipts only: no discovery, verification, persistence or game IO.
    internal void SetThreeClientCopiesForQa()
    {
        _savedCopyChoices=new[]{"12.1.7.71240","12.1.7.71319","12.1.7.71400"}
            .Select((version,index)=>new CopyChoice(new ClientCopyReceipt
            {
                Version=version,CopyRoot=@"C:\synthetic\copy-"+index,
                FullSha256Verified=true,TotalFiles=3,VerifiedFiles=3,Phase="Verified"
            })).ToArray();
        _selectedCopy=_savedCopyChoices[2].Receipt;
        _settings.SelectedClientCopy=_selectedCopy.CopyRoot;
        _savedCopyPage=0;
        DisplayCopyPage();
    }
    private void DisplayCopyPage()
    {
        if(SavedCopiesList==null || ClientCopyPageLabel==null)return;
        var pages=Math.Max(1,(_savedCopyChoices.Length+SavedCopyPageSize-1)/SavedCopyPageSize);
        _savedCopyPage=Math.Clamp(_savedCopyPage,0,pages-1);
        SavedCopiesList.ItemsSource=_savedCopyChoices.Skip(_savedCopyPage*SavedCopyPageSize)
            .Take(SavedCopyPageSize).ToArray();
        SavedCopiesList.SelectedItem=_savedCopyChoices.Skip(_savedCopyPage*SavedCopyPageSize)
            .Take(SavedCopyPageSize).FirstOrDefault(choice=>string.Equals(choice.Receipt.CopyRoot,
                _settings.SelectedClientCopy,StringComparison.OrdinalIgnoreCase));
        PreviousCopyPageButton.Visibility=pages>1 && _savedCopyPage>0
            ? Visibility.Visible:Visibility.Collapsed;
        NextCopyPageButton.Visibility=pages>1 && _savedCopyPage<pages-1
            ? Visibility.Visible:Visibility.Collapsed;
        ClientCopyPageLabel.Visibility=_savedCopyChoices.Length>0?Visibility.Visible:Visibility.Collapsed;
        ClientCopyPageLabel.Text=_savedCopyChoices.Length==0?"No preserved copies":$"Page {_savedCopyPage+1}/{pages} · {_savedCopyChoices.Length} copies";
    }
    private void PreviousCopyPage(object sender,RoutedEventArgs e){_savedCopyPage--;DisplayCopyPage();}
    private void NextCopyPage(object sender,RoutedEventArgs e){_savedCopyPage++;DisplayCopyPage();}

    private void DisplayDestinationPage()
    {
        if(DestinationList==null || DestinationPageLabel==null)return;
        var pages=Math.Max(1,(_destinationChoices.Length+DestinationPageSize-1)/DestinationPageSize);
        _destinationPage=Math.Clamp(_destinationPage,0,pages-1);
        DestinationList.ItemsSource=_destinationChoices.Skip(_destinationPage*DestinationPageSize)
            .Take(DestinationPageSize).ToArray();
        PreviousDestinationPageButton.Visibility=pages>1 && _destinationPage>0
            ? Visibility.Visible:Visibility.Collapsed;
        NextDestinationPageButton.Visibility=pages>1 && _destinationPage<pages-1
            ? Visibility.Visible:Visibility.Collapsed;
        DestinationPageLabel.Visibility=pages>1?Visibility.Visible:Visibility.Collapsed;
        DestinationPageLabel.Text=$"Page {_destinationPage+1}/{pages}";
    }
    private void PreviousDestinationPage(object sender,RoutedEventArgs e){_destinationPage--;DisplayDestinationPage();}
    private void NextDestinationPage(object sender,RoutedEventArgs e){_destinationPage++;DisplayDestinationPage();}

    private void AssetsListResized(object sender,SizeChangedEventArgs e)
    {
        if(AssetsList?.View is not GridView view || view.Columns.Count!=4)return;
        var width=Math.Max(300,AssetsList.ActualWidth-34);
        view.Columns[0].Width=Math.Floor(width*.18);
        view.Columns[1].Width=Math.Floor(width*.15);
        view.Columns[2].Width=Math.Floor(width*.52);
        view.Columns[3].Width=Math.Floor(width*.15);
    }

    private void RefreshCopies(object sender,RoutedEventArgs e) => RefreshCopiesInternal();

    private bool _requiredBuildSearchBusy;
    private async void FindRequiredBuild(object sender,RoutedEventArgs e)
    {
        if (_requiredBuildSearchBusy || _copyCancellation!=null) return;
        _requiredBuildSearchBusy=true;
        try
        {
            var required=LauncherConstants.PinnedServerClientBuild;
            // Do not change selection or game files as a side effect of discovery.
            var destination=CopyDestination.Text;
            var previous=_settings.SelectedClientCopy;
            var knownOriginal=OriginalPath.Text.Trim();
            var copies=await Task.Run(()=>_client.DiscoverPreservedCopies(destination,previous));
            var match=ClientVaultSelectionPolicy.ChooseRequired(copies,required);
            if (match!=null)
            {
                if (!string.Equals(previous,_settings.SelectedClientCopy,StringComparison.OrdinalIgnoreCase))
                    return; // A newer explicit selection wins.
                ApplyExplicitVerifiedCopy(_client.ReadReceipt(match.CopyRoot));
                return;
            }
            var matches=await Task.Run(()=>_client.DiscoverOriginals()
                .Append(knownOriginal).Where(path=>!string.IsNullOrWhiteSpace(path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(path=>_client.ReadOriginalVersion(path)==required).ToArray());
            if (!string.Equals(OriginalPath.Text.Trim(),knownOriginal,StringComparison.OrdinalIgnoreCase)
                || !string.Equals(previous,_settings.SelectedClientCopy,StringComparison.OrdinalIgnoreCase))
                return; // An explicit choice made during scanning wins.
            if (matches.Length==1)
            {
                OriginalPath.Text=matches[0];
                await InspectAsync();
                Status(_inspection?.Version==required
                    ?"Required original found. Choose storage and create a verified copy."
                    :"Original changed during inspection. Search again.");
            }
            else if (matches.Length>1)
            {
                ClientInspectionLabel.Text="Several originals match "+required+". Choose one: "+string.Join(" | ",matches);
                Status("Choose an exact-build original; none was selected automatically.");
            }
            else
            {
                ClientStatus.Text="Required build "+required+" not found in scanned locations. Browse to a lawful local backup or use the official Battle.net acquisition option. Current retail may be newer.";
                Status("Required historical build unavailable locally; no download or update started.");
                ShowLauncherNotice(ClientStatus.Text,"Required client not found",MessageBoxButton.OK,MessageBoxImage.Information);
            }
        }
        catch(Exception ex) { Fail("Required-build discovery stopped safely",ex); }
        finally { _requiredBuildSearchBusy=false; }
    }

    private void OpenOfficialClientSource(object sender,RoutedEventArgs e)
    {
        if (ConfirmApproval("Open Blizzard's official Battle.net download page? This is the current supported distribution channel, not a guarantee of historical build "+LauncherConstants.PinnedServerClientBuild+". Preserve your existing versions before any update. The launcher will not download, repair or modify the game automatically.",
            "Official client acquisition",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        try
        {
            Process.Start(new ProcessStartInfo("https://download.battle.net/en-us/desktop"){UseShellExecute=true});
            Status("Official source opened; rescan after acquisition to compare the exact build.");
        }
        catch(Exception ex) { Fail("Could not open official source",ex); }
    }

    private void RetrySavedCopy(object sender,RoutedEventArgs e)
    {
        // Read-only retry; neither moves game files nor selects an alternative.
        RefreshCopiesInternal();
        if (_selectedCopy is null)
            Status("Selected copy still unavailable. Reconnect its drive or locate its exact folder.");
        else
            Status("Selected verified client recovered: "+_selectedCopy.Version);
    }

    private bool ApplyExplicitVerifiedCopy(ClientCopyReceipt? receipt)
    {
        var choice=VaultRecoveryPolicy.Decide(_settings.SelectedClientCopy,receipt);
        if (choice==VaultRecoveryAction.RejectUnverified)
        {
            ShowLauncherNotice(
                "This exact folder has no complete verified launcher receipt. "
                +"Select the versioned client folder itself; no files were changed.",
                "Client copy not verified",MessageBoxButton.OK,MessageBoxImage.Information);
            return false;
        }
        if (choice==VaultRecoveryAction.ConfirmExplicitVersionChange)
        {
            var previous=Path.GetFileName(_settings.SelectedClientCopy.TrimEnd(
                Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar));
            var selected=Path.GetFileName(receipt!.CopyRoot);
            if (ConfirmApproval(
                "Saved selection: "+previous+"\n"
                +"New selection: "+selected+"\n\n"
                +"Switch to this verified copy? Your other preserved versions will not "
                +"be moved, replaced or deleted.",
                "Confirm explicit client version change",
                MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)
                return false;
        }
        _selectedCopy=receipt!;
        _settings.SelectedClientCopy=receipt!.CopyRoot;
        CopyDestination.Text=Path.GetDirectoryName(receipt.CopyRoot)!;
        SaveSettings();
        RefreshCopiesInternal();
        CheckSpaceInternal();
        CheckCompatibility(null!,null!);
        Status("Explicitly selected verified client: "+receipt.Version);
        return true;
    }

    private void FindExistingCopy(object sender,RoutedEventArgs e)
    {
        // A parent directory may contain multiple historical builds. Never
        // quietly select the first child or choose a version without consent.
        var dialog=new OpenFolderDialog {
            Title="Select the exact retail-<version>-<date>-<id> verified copy folder"
        };
        if (dialog.ShowDialog(this)!=true) return;
        ApplyExplicitVerifiedCopy(_client.ReadReceipt(dialog.FolderName));
    }

    private void SelectCopy(object sender,RoutedEventArgs e)
    {
        if (SavedCopiesList.SelectedItem is not CopyChoice choice)
        {
            ShowLauncherNotice("Select a preserved client copy from the list."); return;
        }
        ApplyExplicitVerifiedCopy(_client.ReadReceipt(choice.Receipt.CopyRoot));
    }

    private void CheckCompatibility(object sender,RoutedEventArgs e)
    {
        if (_selectedCopy==null)
        {
            ClientStatus.Text="Select a fully verified retail copy first."; return;
        }
        var matches=_selectedCopy.Version==LauncherConstants.PinnedServerClientBuild;
        var note=matches
            ? "Client build equals pinned TrinityCore authentication build. Full game login still requires a verified server and loader."
            : $"Client {_selectedCopy.Version} does NOT match the current pinned server {LauncherConstants.PinnedServerClientBuild}. "
            +"Your preserved files are safe; do not claim gameplay compatibility.";
        ClientStatus.Text=note;
        CompatibilityNote.Text=note;
        RefreshSetupGuide();
    }

    private async void CreateCopy(object sender,RoutedEventArgs e) => await BeginCopyAsync(false);
    private async void ResumeCopy(object sender,RoutedEventArgs e) => await BeginCopyAsync(true);
    private void PauseCopy(object sender,RoutedEventArgs e) => _copyCancellation?.Cancel();

    private async Task BeginCopyAsync(bool resume)
    {
        if (_copyCancellation!=null) return;
        try
        {
            if (_inspection==null) await InspectAsync();
            var plan=_inspection!;
            if (!resume && _selectedCopy?.FullSha256Verified==true
                && _selectedCopy.Version==plan.Version
                && string.Equals(_selectedCopy.OriginalRoot,plan.OriginalRoot,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This version already has a verified independent copy. Select it instead.");
            if (string.IsNullOrWhiteSpace(CopyDestination.Text))
                throw new InvalidOperationException("Choose the location to store your copied client.");
            var folder=CopyDestination.Text.Trim();
            var space=_client.CheckSpace(plan,folder);
            string target;
            if (resume)
            {
                var old=_client.ListCopies(folder).FirstOrDefault(c =>
                    !c.FullSha256Verified && c.Version==plan.Version
                    && string.Equals(c.OriginalRoot,plan.OriginalRoot,StringComparison.OrdinalIgnoreCase));
                if (old==null)
                    throw new InvalidOperationException("No interrupted copy of this exact original version exists.");
                target=old.CopyRoot;
            }
            else
            {
                if (!space.EnoughSpace)
                    throw new InvalidOperationException("Not enough disk space for the whole game and a safe reserve.");
                target=ClientManager.NewCopyPath(plan,folder);
                if (ConfirmApproval(
                    $"Original (never modified):\n{plan.OriginalRoot}\n\n"+
                    $"Your independent playable copy:\n{target}\n\n"+
                    $"Game: {GiB(plan.TotalBytes)}  Free: {GiB(space.FreeBytes)}  "+
                    $"Required: {GiB(space.RequiredBytes)}\n\n"+
                    "Copying and SHA-256 verification happen in this launcher. Continue?",
                    "Preserve your retail version", MessageBoxButton.YesNo,
                    MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
            }
            _copyCancellation=new();
            PauseCopyButton.IsEnabled=true;
            PauseCopyButton.Visibility=Visibility.Visible;
            CreateCopyButton.IsEnabled=false;
            ResumeCopyButton.IsEnabled=false;
            _settings.CopiesDirectory=folder;
            SaveSettings();
            var reporter=new Progress<CopyProgress>(p =>
            {
                CopyProgressBar.Value=p.Percent;
                CopyProgressLabel.Text=$"{p.Percent:N1}% · {GiB(p.VerifiedBytes)} / {GiB(p.TotalBytes)} · "
                    +$"{p.VerifiedFiles:N0}/{p.TotalFiles:N0} files · {p.Phase}: {p.CurrentFile}";
            });
            Status(resume?"Resuming checked copy":"Copying the original into a separate private folder");
            // Run hashing in background; UI remains interactive, no external process or scheduler.
            var result=await Task.Run(() => _client.CopyAsync(plan,target,
                reporter,_copyCancellation.Token,resume));
            if (ClientVaultSelectionPolicy.MaySelectNewCopy(result,
                _settings.SelectedClientCopy,LauncherConstants.PinnedServerClientBuild))
            {
                _selectedCopy=result;
                _settings.SelectedClientCopy=result.CopyRoot;
            }
            SaveSettings();
            RefreshCopiesInternal();
            RefreshSetupGuide();
            Status("Full independent client copy verified: "+result.Version);
            ClientStatus.Text="Saved and SHA-256 verified "+result.TotalFiles+" files at "+target
                +". Compatible server still required for gameplay."
                +(string.Equals(_settings.SelectedClientCopy,result.CopyRoot,StringComparison.OrdinalIgnoreCase)
                    ?"":" Previous selection was not replaced. Use the saved-copy list to select explicitly.");
            ShowLauncherNotice("Your independent retail client copy passed all file SHA-256 checks.\n"
                +target+"\n\nThe Battle.net original was untouched.",
                "Client preserved",MessageBoxButton.OK,MessageBoxImage.Information);
        }
        catch(OperationCanceledException)
        {
            Status("Copy paused; the partial version can be resumed from this launcher.");
        }
        catch(Exception ex) { Fail("Client copying stopped safely",ex); }
        finally
        {
            _copyCancellation?.Dispose();
            _copyCancellation=null;
            PauseCopyButton.IsEnabled=false;
            PauseCopyButton.Visibility=Visibility.Collapsed;
            ResumeCopyButton.IsEnabled=true;
            CheckSpaceInternal();
        }
    }

    private void OpenClient(object sender,RoutedEventArgs e) => MainTabs.SelectedItem=ClientTab;
    private void OpenReleases(object sender,RoutedEventArgs e)
    {
        ResetServerReleaseContext();
        MainTabs.SelectedItem=ReleasesTab;
    }

    private void OpenLinuxServerReleases(object sender,RoutedEventArgs e)
    {
        if(Platform(ServerPlatform)!="Linux")
        {
            WizardFeedback.Text="No verified Windows server installer is available in this setup flow. Return to server preparation to review your existing installation.";
            return;
        }
        if(_serverReleaseContext)return;
        _serverReleaseReturnStep=_wizardStep;
        _serverReleasePreviousPlatform=DownloadPlatform.SelectedIndex;
        _serverReleaseContext=true;
        DownloadPlatform.SelectedIndex=1; // Linux even when generic Downloads was Windows
        DownloadPlatform.IsEnabled=false;
        ReleaseSelector.Visibility=Visibility.Collapsed;
        ApplyServerReleasePresentation();
        MainTabs.SelectedItem=ReleasesTab;
        FilterReleaseAssets();
        UpdateWorkbenchNavigation();
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem==ReleasesTab&&_serverReleaseContext)
                FocusAndReveal(DiscoverExistingFromPackagesButton);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
        Status("Server installer availability. No package downloaded or server changed.");
    }

    private void ResetServerReleaseContext()
    {
        if(!_serverReleaseContext)return;
        _serverReleaseContext=false;
        DownloadPlatform.IsEnabled=true;
        ReleaseSelector.Visibility=Visibility.Visible;
        DownloadPlatform.SelectedIndex=_serverReleasePreviousPlatform;
        ApplyServerReleasePresentation();
        FilterReleaseAssets();
    }

    private void ApplyServerReleasePresentation()
    {
        var general=_serverReleaseContext?Visibility.Collapsed:Visibility.Visible;
        GeneralReleaseHeader.Visibility=general;
        GeneralReleaseDetails.Visibility=general;
        GeneralReleaseAssetsPanel.Visibility=general;
        ReleasePlatformLabel.Visibility=general;
        DownloadPlatform.Visibility=general;
        ServerReleaseContextPanel.Visibility=_serverReleaseContext?Visibility.Visible:Visibility.Collapsed;
        Grid.SetColumnSpan(ReleaseMainPanel,_serverReleaseContext?2:1);
        RefreshReleaseFeedButton.Content=_serverReleaseContext?"Recheck installer availability":"Refresh";
    }

    private void DiscoverExistingFromPackages(object sender,RoutedEventArgs e)
    {
        if(!_serverReleaseContext)return;
        ReturnFromServerReleases(sender,e);
        OpenCustomDiscoveryFromReady(sender,e);
    }

    private void ReturnFromServerReleases(object sender,RoutedEventArgs e)
    {
        if(!_serverReleaseContext)return;
        var step=_serverReleaseReturnStep;
        ResetServerReleaseContext();
        // The special-purpose page is not another server-wizard step. The
        // B/Alt+Left path must not navigate to a stale Downloads/Players page.
        if(_workspaceBackStack.Count>0 &&
            _workspaceBackStack.Peek()==MainTabs.Items.IndexOf(ServersTab))
            _workspaceBackStack.Pop();
        _navigatingBack=true;
        try{MainTabs.SelectedItem=ServersTab;}
        finally{_navigatingBack=false;}
        SetWizardStep(step);
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem==ServersTab && _wizardStep==step)
            {
                Control target=step==5
                    ?(WizardReadyCustomButton.IsVisible&&WizardReadyCustomButton.IsEnabled
                        ?WizardReadyCustomButton:WizardViewReleasesButton)
                    :step==3&&WizardCustomInstallPath.IsVisible?WizardCustomInstallPath:
                        step==4?ServerStaging:ServerStepFocusControl();
                if(target.IsVisible&&target.IsEnabled)FocusAndReveal(target);
            }
        }),System.Windows.Threading.DispatcherPriority.Loaded);
    }

    internal void OpenLinuxServerReleasesForQa()=>
        OpenLinuxServerReleases(this,new RoutedEventArgs());
    internal bool ServerReleaseContextForQa=>_serverReleaseContext;
    private void OpenServer(object sender,RoutedEventArgs e)
    {
        MainTabs.SelectedItem=ServersTab;
        if(_serverSessionVerified)SetWizardStep(3);
    }
    private void TabsChanged(object sender,SelectionChangedEventArgs e)
    {
        if (e.Source!=MainTabs) return;
        if(MainTabs.SelectedItem!=ReleasesTab&&_serverReleaseContext)ResetServerReleaseContext();
        if (MainTabs.SelectedItem==ClientTab) RefreshCopiesInternal();
        if (MainTabs.SelectedItem==BackupsTab) RefreshBackupGuidance();
        // Re-evaluate the session-only SSH prerequisite after returning
        // from Server review/sign-in. Never reuse stale account-button state.
        if (MainTabs.SelectedItem==AccountsTab) RefreshPlayerFormReadiness();
        if (MainTabs.SelectedItem==ServersTab)
        {
            RefreshStagePackageReadiness();
            RefreshServiceActionReadiness();
        }
        UpdateWorkbenchNavigation();
        RefreshSetupGuide();
    }

    private async void RefreshReleases(object sender,RoutedEventArgs e)
        => await RefreshReleaseListAsync(true);

    private void RefreshNativeUpdateActionButtons()
    {
        // Both existing owner controls use SelfUpdate: an explicit user action
        // that re-fetches live GitHub release metadata before any approval.
        // Never remove the retry action simply because no update is offered.
        if(OverviewInstallUpdateButton is null||SelfUpdateButton is null)return;
        var canCheck=LauncherRuntimeChannel.AllowInPlaceUpdate;
        var recovery=NativeUpdateRecovery.ReviewBeforeNewUpdate(NativeUpdateInstalledExe);
        var title=_launcherUpdateBusy
            ? _nativeUpdatePhase
            : ComponentTransferBusy
                ? "Finish component transfer first"
                : StreamingMutationBusy
            ? "Finish streaming host action first"
            : ManagementActionBusy
            ? "Finish server or player request first"
            : !recovery.CanBegin
            ? "Review launcher update recovery"
            : _releaseMetadataFresh && _latestNativeUpdate is not null
                ? "Install "+_latestNativeUpdate.Release.Tag
                : "Check for launcher updates";
        OverviewInstallUpdateButton.Content=title;
        SelfUpdateButton.Content=title;
        OverviewInstallUpdateButton.Visibility=canCheck?Visibility.Visible:Visibility.Collapsed;
        SelfUpdateButton.Visibility=canCheck?Visibility.Visible:Visibility.Collapsed;
        OverviewInstallUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;
        SelfUpdateButton.IsEnabled=canCheck&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ComponentTransferBusy&&!ManagementActionBusy;
    }

    private void SetNativeUpdatePhase(string phase)
    {
        _nativeUpdatePhase=phase;
        RefreshNativeUpdateActionButtons();
    }

    private void RefreshTransferControls()
    {
        RefreshNativeUpdateActionButtons();
        RefreshReleaseStageReview();
        RefreshStagePackageReadiness();
        RefreshManagementReadiness();
    }

    private void RefreshManagementReadiness()
    {
        RefreshServiceActionReadiness();
        RefreshPlayerFormReadiness();
    }

    private void RefreshManagementLifecycleControls()
    {
        RefreshNativeUpdateActionButtons();
        RefreshManagementReadiness();
        RefreshStreamingDuringNativeUpdate();
    }

    // Hosted original WPF controls only. Never invoke a remote command,
    // SOAP request, elevated helper or real updater.
    internal void SetSyntheticManagementBusyForQa(bool service,bool player)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R224 hosted WPF only.");
        _serviceActionBusy=service;
        _playerActionBusy=player;
        RefreshManagementLifecycleControls();
    }

    // Hosted original WPF only: render the real busy policy without a
    // download, upload, update helper, network connection or owner action.
    internal void SetSyntheticTransferStateForQa(bool download,bool upload,
        bool nativeUpdate,string phase="Checking launcher update…")
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R221 hosted WPF only.");
        _componentDownloadBusy=download;
        _stagePackageBusy=upload;
        _launcherUpdateBusy=nativeUpdate;
        _nativeUpdatePhase=phase;
        RefreshTransferControls();
    }

    internal void SetSyntheticHistoricalTransferForQa(bool busy)
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true" || Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("Historical transfer fixture is hosted-only.");
        _historicalMetadataBusy=busy;
        RefreshTransferControls();
    }

    private void PresentRuntimeUpdates()
    {
        // A stale or failed feed must never claim the owner is up to date, nor
        // present an old update as still eligible for installation.
        var recovery=NativeUpdateRecovery.ReviewBeforeNewUpdate(NativeUpdateInstalledExe);
        _latestNativeUpdate=_releaseMetadataFresh && recovery.CanBegin
            ?ReleaseClient.FindLatestNativeUpdate(_releases,LauncherConstants.AppVersion)
            :null;
        var native=!recovery.CanBegin
            ?"Launcher update paused: "+recovery.Guidance
            :!_releaseMetadataFresh
                ?"Launcher updates have not been verified. Use Check for launcher updates to retry."
            :_latestNativeUpdate is null
                ?ReleaseClient.DescribeUnavailableNativeUpdate(_releases,LauncherConstants.AppVersion)
                :"New launcher "+_latestNativeUpdate.Release.Tag+" available (GitHub SHA-256 metadata present; download not yet verified).";
        var details=_releaseMetadataFresh
            ?ReleaseClient.DescribePublishedComponents(_releases)
            :"Published components were not checked.";
        RuntimeUpdatesSummary.Text=native+" "+details;
        ReleaseUpdateSummary.Text=native+" "+details;
        // Native recovery status is always local, independent of GitHub.
        // Hosted disposable WPF acceptance follows the same effective EXE
        // as the eligibility check; production's fixture path is always null.
        RefreshNativeRecoveryDiagnostics(_r214QaInstalledExe is null
            ?null:NativeUpdateRecovery.JournalFor(_r214QaInstalledExe));
        RefreshNativeUpdateActionButtons();
    }

    private void RefreshNativeRecoveryDiagnostics(string? journalForQa=null)
    {
        if(NativeRecoveryGuidance is null || NativeOrphanCopyDiagnostic is null)
            return;
        var installed=Environment.ProcessPath;
        if(journalForQa is null && string.IsNullOrWhiteSpace(installed))return;
        var journal=journalForQa??NativeUpdateRecovery.JournalFor(installed!);
        // All of these operations are read-only; helper validation checks
        // filename, path, reparse points and original SHA-256.
        var review=NativeUpdateRecovery.Inspect(journal);
        var guide=NativeUpdateRecovery.DescribeOwnerAction(journal);
        var orphan=NativeUpdateRecovery.DescribeOrphanedDiagnostic(journal);
        NativeRecoveryCopyInstructions.Visibility=guide.CanCopy
            ?Visibility.Visible:Visibility.Collapsed;
        NativeRecoveryCopyInstructions.IsEnabled=guide.CanCopy;
        NativeOrphanCopyDiagnostic.Visibility=orphan.CanCopy
            ?Visibility.Visible:Visibility.Collapsed;
        NativeOrphanCopyDiagnostic.IsEnabled=orphan.CanCopy;
        NativeRecoveryGuidance.Visibility=review.State=="none"
            ?Visibility.Collapsed:Visibility.Visible;
        // Never send controller A back to an Update/refusal loop merely
        // because no verified original recovery helper can be copied.
        NativeRecoveryRecheckButton.Visibility=review.State=="none"
            ?Visibility.Collapsed:Visibility.Visible;
        NativeRecoveryRecheckButton.IsEnabled=review.State!="none";
        NativeRecoveryGuidance.Text=guide.State=="none"?""
            :"Native update recovery ("+guide.State+"): "+guide.Guidance;
    }

    private void RecheckNativeRecovery(object sender,RoutedEventArgs e)
    {
        // Explicit local-only review. Does NOT update, download, roll back,
        // elevate, execute a recovery helper or modify streaming hosts.
        var readiness=NativeUpdateRecovery.ReviewBeforeNewUpdate(NativeUpdateInstalledExe);
        PresentRuntimeUpdates();
        if(readiness.CanBegin)
        {
            DownloadsLog.Text="Read-only recovery check: "+readiness.Guidance
                +" Use the existing built-in launcher update button for a NEW check.";
            Dispatcher.BeginInvoke(new Action(()=>
            {
                if(MainTabs.SelectedItem==ReleasesTab
                    &&SelfUpdateButton.IsVisible&&SelfUpdateButton.IsEnabled)
                    FocusAndReveal(SelfUpdateButton);
            }),System.Windows.Threading.DispatcherPriority.Loaded);
        }
        else
            DownloadsLog.Text="Read-only recovery check: "+readiness.Guidance
                +" No update, helper or recovery command was executed.";
    }

    // Route a blocked in-place update to the EXISTING read-only WPF recovery
    // area. Do not fetch a release, request UAC or invoke the update helper.
    // In particular, a receipt arising DURING a GitHub check is NOT "up to date".
    private void PresentBlockedNativeRecovery(
        NativeUpdateRecovery.StartReadiness blocked,bool ownerNotice)
    {
        if(blocked.CanBegin)
            throw new InvalidOperationException("Recovery review requires a blocked transaction.");
        ResetServerReleaseContext();
        MainTabs.SelectedItem=ReleasesTab;
        RefreshNativeRecoveryDiagnostics(_r214QaInstalledExe is null
            ?null:NativeUpdateRecovery.JournalFor(_r214QaInstalledExe));
        var message="Built-in launcher update paused: "+blocked.Guidance;
        DownloadsLog.Text=message;
        ReleaseUpdateSummary.Text=message;
        RefreshNativeUpdateActionButtons();
        // A modal launcher notice temporarily owns controller focus.
        // Schedule the safe original WPF recheck target AFTER it closes.
        if(ownerNotice)
            ShowLauncherNotice(blocked.Guidance,
                "Review native launcher recovery first",
                MessageBoxButton.OK,MessageBoxImage.Warning);
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem==ReleasesTab
                &&NativeRecoveryRecheckButton.IsVisible
                &&NativeRecoveryRecheckButton.IsEnabled)
                FocusAndReveal(NativeRecoveryRecheckButton);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
    }

    // Only the hosted synthetic acceptance can substitute a temporary
    // isolated journal. Never allow this entrypoint on an owner's install.
    internal void RefreshNativeRecoveryForQa(string journal)
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            || string.IsNullOrWhiteSpace(temp)
            || !Path.GetFullPath(journal).StartsWith(
                Path.GetFullPath(temp).TrimEnd(Path.DirectorySeparatorChar)
                +Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Not a hosted isolated journal.");
        RefreshNativeRecoveryDiagnostics(journal);
    }

    // Hosted CI only: display the same real WPF update controls against a
    // bounded disposable executable and receipt; never run any updater helper.
    internal void PresentSyntheticNativeRecoveryPreflightForQa(string installed)
    {
        var temp=Environment.GetEnvironmentVariable("RUNNER_TEMP");
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||string.IsNullOrWhiteSpace(temp)
            ||!Path.GetFullPath(installed).Equals(Path.GetFullPath(Path.Combine(
                temp,"r214-native-recovery-disposable","installed",
                "WoW-Retail-Singleplayer.exe")),StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("R214 requires exact hosted disposable fixture.");
        _r214QaInstalledExe=installed;
        PresentRuntimeUpdates();
        RefreshNativeRecoveryForQa(NativeUpdateRecovery.JournalFor(installed));
    }

    // Hosted original WPF fixture only. Invoke the SAME routing as the real
    // owner path, but only with the bounded disposable R214 native EXE.
    internal bool RouteSyntheticBlockedNativeRecoveryForQa(string installed)
    {
        PresentSyntheticNativeRecoveryPreflightForQa(installed);
        var review=NativeUpdateRecovery.ReviewBeforeNewUpdate(installed);
        if(review.CanBegin)return false;
        PresentBlockedNativeRecovery(review,false);
        return true;
    }

    // A verified download may take long enough for a separate updater to
    // leave a recovery receipt. Keep the current window running and use the
    // same read-only RP6 recovery route before handing off to the helper.
    private bool RoutePendingNativeRecoveryBeforeHandoff()
    {
        var readiness=NativeUpdateRecovery.ReviewBeforeNewUpdate(NativeUpdateInstalledExe);
        if(readiness.CanBegin)return false;
        PresentBlockedNativeRecovery(readiness,false);
        return true;
    }

    // Hosted-only fixture path is bounded by the existing R214 preflight.
    // No HTTP, download, update helper or owner executable is touched.
    internal bool RouteSyntheticNativeHandoffForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||_r214QaInstalledExe is null)
            throw new InvalidOperationException("R219 requires the hosted R214 fixture.");
        return RoutePendingNativeRecoveryBeforeHandoff();
    }

    // Common stale-response gate for startup, explicit refresh and self-update.
    // Only the most recently issued metadata request can mutate release UI.
    private bool AcceptReleaseMetadata(long request,IReadOnlyList<ProjectRelease> releases)
    {
        if(request!=_releaseCheckEpoch)return false;
        // Both explicit native checks and ordinary refreshes own the same
        // accepted release objects. Selection events during rebinding must
        // not temporarily authorize a stale component.
        var previouslySelected=(ReleaseSelector.SelectedItem as ProjectRelease)?.Tag;
        _releaseMetadataFresh=false;
        _releases=releases;
        ReleaseSelector.ItemsSource=releases;
        var selected=releases.ToList().FindIndex(r=>r.Tag==previouslySelected);
        if(selected<0 && releases.Count>0)selected=0;
        ReleaseSelector.SelectedIndex=selected;
        FilterReleaseAssets();
        AssetsList.SelectedIndex=-1;
        _releaseMetadataFresh=true;
        RefreshReleaseStageReview();
        return true;
    }

    private bool IsCurrentReleaseSelection(ProjectRelease? release)
        =>_releaseMetadataFresh && release is not null
            && _releases.Any(item=>ReferenceEquals(item,release));

    // Hosted original WPF only: exercise the exact accepted-feed rebinding
    // and real component readiness without HTTP or any package download.
    internal bool VerifySyntheticComponentFeedReplacementForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R222 hosted WPF only.");
        SetSyntheticReleaseForQa(true);
        var old=(ProjectRelease)ReleaseSelector.SelectedItem;
        var oldAsset=(ReleaseAsset)AssetsList.SelectedItem;
        var ready=DownloadVerifiedAssetButton.IsEnabled;
        var changed=new ReleaseAsset(oldAsset.Name,oldAsset.Size,oldAsset.Url,
            null,oldAsset.Component,oldAsset.Platform);
        var replacement=new ProjectRelease(old.Tag,"Synthetic replacement",
            false,DateTimeOffset.UtcNow,"",new[]{changed});
        var request=++_releaseCheckEpoch;
        var accepted=AcceptReleaseMetadata(request,new[]{replacement});
        var rebound=ReferenceEquals(ReleaseSelector.SelectedItem,replacement)
            && !IsCurrentReleaseSelection(old)
            && AssetsList.SelectedIndex==-1
            && !DownloadVerifiedAssetButton.IsEnabled;
        AssetsList.SelectedIndex=0;
        var invalid=ReferenceEquals(AssetsList.SelectedItem,changed)
            && !DownloadVerifiedAssetButton.IsEnabled;
        var staleRejected=!AcceptReleaseMetadata(request-1,new[]{old})
            && ReferenceEquals(ReleaseSelector.SelectedItem,replacement)
            && !DownloadVerifiedAssetButton.IsEnabled;
        var empty=AcceptReleaseMetadata(++_releaseCheckEpoch,Array.Empty<ProjectRelease>())
            && ReleaseSelector.SelectedItem is null
            && AssetsList.SelectedItem is null
            && !DownloadVerifiedAssetButton.IsEnabled;
        SetSyntheticReleaseForQa(true);
        return ready&&accepted&&rebound&&invalid&&staleRejected&&empty
            &&DownloadVerifiedAssetButton.IsEnabled;
    }

    internal bool VerifySyntheticReleaseOrderForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Synthetic feed order is hosted-only.");
        const string tag="v0.3.17-native-preview";
        const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
        var asset=new ReleaseAsset(name,2_000_000,
            "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
                +tag+"/"+name,new string('b',64),"Launcher","Windows");
        var freshReleases=new[]{new ProjectRelease(tag,"Synthetic current feed",
            true,DateTimeOffset.UtcNow,"",new[]{asset})};
        var older=++_releaseCheckEpoch;
        var latest=++_releaseCheckEpoch;
        var accepted=AcceptReleaseMetadata(latest,freshReleases);
        var rejected=!AcceptReleaseMetadata(older,Array.Empty<ProjectRelease>());
        PresentRuntimeUpdates();
        return accepted&&rejected&&_releaseMetadataFresh
            &&_latestNativeUpdate?.Release.Tag==tag
            &&SelfUpdateButton.Content?.ToString()=="Install "+tag
            &&OverviewInstallUpdateButton.Content?.ToString()=="Install "+tag;
    }

    private async Task RefreshReleaseListAsync(bool showError)
    {
        // A transfer already in progress owns its selected metadata.
        if(_launcherUpdateBusy)return;
        if(ComponentTransferBusy)
        {
            Status("Finish the current component transfer before refreshing releases.");
            return;
        }
        var request=++_releaseCheckEpoch;
        ReleasesStatus.Text="Checking official GitHub releases…";
        RuntimeUpdatesSummary.Text="Checking all published components and launcher updates…";
        ReleaseUpdateSummary.Text="Checking release versions and checksum availability…";
        _releaseMetadataFresh=false;
        _latestNativeUpdate=null;
        RefreshNativeUpdateActionButtons();
        RefreshReleaseStageReview();
        try
        {
            var releases=await _releasesClient.GetReleasesAsync(CancellationToken.None);
            if(!AcceptReleaseMetadata(request,releases))return;
            ReleasesStatus.Text=$"{releases.Count} public release(s) checked at runtime; downloads require a valid SHA-256.";
            OverviewRelease.Text=releases.Count>0?releases[0].Tag:"No releases available";
            PresentRuntimeUpdates();
            RefreshSetupGuide();
        }
        catch(Exception ex)
        {
            // A superseded response/error cannot turn a newer verified feed
            // into a false offline state or replace the current RP6 button.
            if(request!=_releaseCheckEpoch)return;
            _releaseMetadataFresh=false;
            // Do not keep a stale Install label after the live feed fails.
            _latestNativeUpdate=null;
            PresentRuntimeUpdates();
            RefreshReleaseStageReview();
            var notice="Update check unavailable: "+ex.Message
                +". Your installed launcher and game were not changed. Retry from Releases & Updates.";
            ReleasesStatus.Text=notice;
            RuntimeUpdatesSummary.Text=notice;
            ReleaseUpdateSummary.Text=notice;
            if (showError) Fail("GitHub release check",ex);
        }
    }

    private void FilterReleases(object sender,SelectionChangedEventArgs e)
        => FilterReleaseAssets();

    private bool CurrentServerMatchesVerifiedSession() =>
        _serverSessionVerified
        && string.Equals(_settings.ServerHost,ServerHost.Text.Trim(),
            StringComparison.OrdinalIgnoreCase)
        && _settings.ServerSshUser==ServerUser.Text.Trim()
        && _settings.ServerSshPort.ToString()==ServerPort.Text.Trim()
        && _settings.ServerPlatform==Platform(ServerPlatform)
        && _settings.ServerSshKeyPath==ServerKeyPath.Text.Trim()
        && _settings.ServerHostKeySha256==ServerFingerprint.Text.Trim();

    private ServerStageDecision CurrentStageDecision() =>
        ServerStagePolicy.Review(_stagedAsset,_stagedFile,_stagedReleaseTag,
            Path.Combine(LocalSettings.Home,"packages"),
            Platform(ServerPlatform),ServerStaging.Text.Trim(),
            _stagedVerifiedThisSession,_serverSessionVerified,
            CurrentServerMatchesVerifiedSession());

    private void RefreshStagePackageReadiness()
    {
        if(StagePackageButton is null || StagePackageReadinessText is null
            || ServerPlatform is null || ServerStaging is null
            || ServerHost is null || ServerUser is null || ServerPort is null
            || ServerFingerprint is null || ServerKeyPath is null)
            return;
        var decision=CurrentStageDecision();
        StagePackageReadinessText.Text=decision.Heading+". "+
            (decision.CanStage?_stagedAsset?.Name+" · ":"")+decision.NextAction;
        StagePackageReadinessText.ToolTip=decision.Explanation;
        StagePackageButton.IsEnabled=decision.CanStage && !_stagePackageBusy && !_historicalMetadataBusy
            && !_componentDownloadBusy && !_launcherUpdateBusy;
        if(PrepareInstallBundleButton is not null)
        {
            // Keep the existing status-first controls in their original viewport.
            // No package means no installation action; busy alone only disables it.
            PrepareInstallBundleButton.Visibility=HasEligibleInstallBundle()
                ?Visibility.Visible:Visibility.Collapsed;
            PrepareInstallBundleButton.IsEnabled=CanPrepareInstallBundle();
        }
        if(StagePreparedInstallButton is not null)
        {
            StagePreparedInstallButton.Visibility=HasPreparedInstall()?Visibility.Visible:Visibility.Collapsed;
            StagePreparedInstallButton.IsEnabled=CanStagePreparedInstall();
        }
        if(RunGuardedProvisioningButton is not null)
        {
            RunGuardedProvisioningButton.Visibility=HasStagedProvisioning()?Visibility.Visible:Visibility.Collapsed;
            RunGuardedProvisioningButton.IsEnabled=CanRunProvisioning();
        }
    }

    private void RevokeServerVerificationAfterIdentityEdit()
    {
        ++_serverVerificationEpoch; // Also invalidates any in-flight SSH check.
        ++_customInstallEpoch; // A prior path result must not cross SSH identities.
        _customInstallFinding=null;
        if(!_serverSessionVerified || CurrentServerMatchesVerifiedSession())return;
        _serverSessionVerified=false;
        _serverInspected=false;
        _serverInventory=null;
        _serverSetupReviewed=false;
        _optionalFolderJourney=false;
        _stagingReady=false;
        _stagingCheckCompleted=false;
        _serverScanError=null;
        InvalidateServiceObservation();
        RefreshPlayerFormReadiness();
        RefreshSetupGuide();
    }

    private void StageServerPlatformChanged(object sender,SelectionChangedEventArgs e)
    {
        RevokeServerVerificationAfterIdentityEdit();
        InvalidateServiceObservation();
        RefreshStagePackageReadiness();
    }

    private void StageServerIdentityChanged(object sender,TextChangedEventArgs e)
    {
        // Staging-directory edits do not change the pinned SSH identity.
        if(ReferenceEquals(sender,ServerHost) || ReferenceEquals(sender,ServerUser)
            || ReferenceEquals(sender,ServerPort) || ReferenceEquals(sender,ServerKeyPath)
            || ReferenceEquals(sender,ServerFingerprint))
            RevokeServerVerificationAfterIdentityEdit();
        InvalidateServiceObservation();
        RefreshStagePackageReadiness();
        RefreshServerStepFocusCue();
        RefreshFirstRunTaskGuidance();
    }

    private void FilterReleaseAssets()
    {
        if (AssetsList==null || ReleaseSelector==null || DownloadPlatform==null) return;
        var release=ReleaseSelector.SelectedItem as ProjectRelease;
        var platform=Platform(DownloadPlatform);
        _assetFiltered=_serverReleaseContext
            ?_releases.SelectMany(r=>r.Assets)
                .Where(ServerLinuxReleasePolicy.IsLinux71240Candidate).ToArray()
            :release?.Assets.Where(a=>platform=="All"
                || a.Platform==platform || a.Platform=="Universal").ToArray()
                ?? Array.Empty<ReleaseAsset>();
        _assetPage=0;
        DisplayAssetPage();
    }
    private void DisplayAssetPage()
    {
        if(AssetsList==null || AssetPageLabel==null) return;
        var pageCount=Math.Max(1,(_assetFiltered.Length+AssetPageSize-1)/AssetPageSize);
        _assetPage=Math.Clamp(_assetPage,0,pageCount-1);
        AssetsList.ItemsSource=_assetFiltered.Skip(_assetPage*AssetPageSize)
            .Take(AssetPageSize).ToArray();
        PreviousAssetPageButton.Visibility=pageCount>1 && _assetPage>0
            ? Visibility.Visible:Visibility.Collapsed;
        NextAssetPageButton.Visibility=pageCount>1 && _assetPage<pageCount-1
            ? Visibility.Visible:Visibility.Collapsed;
        AssetPageLabel.Visibility=pageCount>1?Visibility.Visible:Visibility.Collapsed;
        AssetPageLabel.Text=$"Page {_assetPage+1} of {pageCount}  |  {_assetFiltered.Length} available assets";
        RefreshReleaseStageReview();
    }
    private void ReviewReleaseAsset(object sender,SelectionChangedEventArgs e)
        => RefreshReleaseStageReview();

    private void RefreshReleaseStageReview()
    {
        if (ReleaseStageReadinessText is null || DownloadVerifiedAssetButton is null
            || ReleaseSelector is null || AssetsList is null || DownloadPlatform is null)
            return;
        if(_serverReleaseContext)
        {
            var explanation=ServerLinuxReleasePolicy.GuidedPackageStatus(_assetFiltered.Length,_releaseMetadataFresh);
            ServerReleaseContextText.Text=explanation+
                "\n\nAlready have TrinityCore? Choose Find existing server installation. Otherwise save your connection and recheck installer availability later. No download is needed now.";
            ReleaseStageReadinessText.Text=explanation;
            ReleaseStageReadinessText.ToolTip="No source-attested client authentication proof.";
            DownloadVerifiedAssetButton.IsEnabled=false;
            return;
        }
        var selectedRelease=ReleaseSelector.SelectedItem as ProjectRelease;
        var plan=ReleaseStagePolicy.Inspect(
            selectedRelease,AssetsList.SelectedItem as ReleaseAsset,
            Platform(DownloadPlatform),IsCurrentReleaseSelection(selectedRelease));
        ReleaseStageReadinessText.Text=plan.Heading+". "+plan.NextAction;
        ReleaseStageReadinessText.ToolTip=plan.Explanation;
        DownloadVerifiedAssetButton.IsEnabled=plan.CanStage && !_launcherUpdateBusy
            && !ComponentTransferBusy;
        if(_launcherUpdateBusy||ComponentTransferBusy)
            ReleaseStageReadinessText.Text="Finish the current launcher update or component transfer first. "+plan.Heading;
    }

    private void InspectLauncherRollback(object sender,RoutedEventArgs e)
    {
        // This only lists previous native EXEs beside the current launcher;
        // it cannot install/recover them and never inspects the WoW client.
        var report=LauncherRollbackInspector.Inspect(Environment.ProcessPath);
        LauncherRecoveryStatus.Text=report.Explanation;
        Status(report.CandidateCount==0
            ? "No previous launcher recovery candidate found."
            : "Previous launcher file(s) found; automatic rollback remains disabled.");
    }

    private void PreviousAssetPage(object sender,RoutedEventArgs e)
    {
        _assetPage--;
        DisplayAssetPage();
    }
    private void NextAssetPage(object sender,RoutedEventArgs e)
    {
        _assetPage++;
        DisplayAssetPage();
    }

    private async void DownloadAsset(object sender,RoutedEventArgs e)
    {
        if(_launcherUpdateBusy||ComponentTransferBusy)
        {
            Status("Finish the current launcher update or component transfer first.");
            return;
        }
        var release=ReleaseSelector.SelectedItem as ProjectRelease;
        var asset=AssetsList.SelectedItem as ReleaseAsset;
        var review=ReleaseStagePolicy.Inspect(release,asset,Platform(DownloadPlatform),
            IsCurrentReleaseSelection(release)&&!_serverReleaseContext);
        RefreshReleaseStageReview();
        if (!review.CanStage || release is null || asset is null)
        {
            DownloadsLog.Text=review.Heading+": "+review.Explanation;
            return;
        }
        // Own the shared release transfer controls until this await finishes.
        _componentDownloadBusy=true;
        // A newly requested download invalidates the previously staged
        // asset. A failed download never leaves an old package selectable.
        _stagedVerifiedThisSession=false;
        _stagedFile=null;
        _stagedAsset=null;
        _stagedReleaseTag=null;
        RefreshStagePackageReadiness();
        // The downloader independently verifies the full byte digest/length.
        try
        {
            RefreshTransferControls();
            DownloadsLog.Text="Downloading and checking SHA-256: "+asset.Name;
            var progress=new Progress<double>(p=>DownloadProgressBar.Value=p);
            _stagedFile=await _releasesClient.DownloadVerifiedAsync(asset,release.Tag,
                progress,CancellationToken.None,cacheDirectory:_settings.CacheDirectory,
                originalClientRoot:OriginalPath.Text,selectedClientRoot:_settings.SelectedClientCopy);
            _stagedAsset=asset;
            _stagedReleaseTag=release.Tag;
            _stagedVerifiedThisSession=true;
            RefreshStagePackageReadiness();
            DownloadsLog.Text="SHA-256 verified: "+_stagedFile+
                "\nStaged only. No live server files changed.";
            Status("Source-linked GitHub asset verified and staged.");
        }
        catch(Exception ex)
        {
            RefreshStagePackageReadiness();
            Fail("Release download refused",ex);
        }
        finally
        {
            _componentDownloadBusy=false;
            RefreshTransferControls();
        }
    }

    private void OpenGitHubReleases(object sender,RoutedEventArgs e) =>
        OpenUrl("https://github.com/WillDeVos/wow-retail-singleplayer/releases");

    private void OpenPackageFolder(object sender,RoutedEventArgs e)
    {
        var path=Path.Combine(LocalSettings.Home,"packages");
        Directory.CreateDirectory(path);
        Process.Start(new ProcessStartInfo { FileName=path,UseShellExecute=true });
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo { FileName=url,UseShellExecute=true });

    private async void SelfUpdate(object sender,RoutedEventArgs e)
    {
        if(!LauncherRuntimeChannel.AllowInPlaceUpdate)
        {
            ShowLauncherNotice(
                "This legacy isolated QA channel cannot run the standard launcher self-updater. Update your existing installed custom launcher using only its built-in Update button; do not extract replacement files manually.",
                "RP6 portable QA: updates disabled",
                MessageBoxButton.OK,MessageBoxImage.Information);
            return;
        }
        if (_launcherUpdateBusy) return;
        if(StreamingMutationBusy)
        {
            Status("Finish the current streaming registration or restart before checking launcher updates.");
            return;
        }
        if(ComponentTransferBusy)
        {
            Status("Finish the current component download or private staging transfer before checking launcher updates.");
            return;
        }
        if(ManagementActionBusy)
        {
            Status("Finish the current server service or player request before checking launcher updates.");
            return;
        }
        // Do not touch GitHub, prompt for an install, download a candidate or
        // terminate the original process if a recovery receipt is unfinished.
        var starting=NativeUpdateRecovery.ReviewBeforeNewUpdate(
            Environment.ProcessPath);
        if(!starting.CanBegin)
        {
            PresentBlockedNativeRecovery(starting,true);
            return;
        }
        _launcherUpdateBusy=true;
        // Supersede any slow startup/background GitHub feed. The fresh
        // explicit owner request alone decides whether an update is offered.
        var request=++_releaseCheckEpoch;
        _releaseMetadataFresh=false;
        _latestNativeUpdate=null;
        SelfUpdateButton.IsEnabled=false;
        OverviewInstallUpdateButton.IsEnabled=false;
        try
        {
            SetNativeUpdatePhase("Checking launcher update…");
            RefreshTransferControls();
            RefreshStreamingDuringNativeUpdate();
            DownloadsLog.Text="Checking published native Windows versions…";
            // Fetch fresh release metadata on user action even if the startup check already ran.
            var freshReleases=await _releasesClient.GetReleasesAsync(CancellationToken.None);
            if(!AcceptReleaseMetadata(request,freshReleases))
            {
                DownloadsLog.Text="A newer launcher metadata check superseded this request; no installation attempted.";
                return;
            }
            ReleasesStatus.Text=$"{freshReleases.Count} public release(s) checked at runtime; downloads require a valid SHA-256.";
            OverviewRelease.Text=freshReleases.Count>0?freshReleases[0].Tag:"No releases available";
            PresentRuntimeUpdates();
            // The receipt can appear while a release request is awaiting
            // GitHub. Refuse before interpreting a null Install offer as
            // "latest version": that would conceal a needed recovery.
            var afterFeed=NativeUpdateRecovery.ReviewBeforeNewUpdate(
                Environment.ProcessPath);
            if(!afterFeed.CanBegin)
            {
                PresentBlockedNativeRecovery(afterFeed,false);
                return;
            }
            var update=_latestNativeUpdate;
            if (update is null)
            {
                var unavailable=ReleaseClient.DescribeUnavailableNativeUpdate(
                    _releases,LauncherConstants.AppVersion);
                DownloadsLog.Text=unavailable;
                ShowLauncherNotice(unavailable,"No verified launcher update available",
                    MessageBoxButton.OK,MessageBoxImage.Information);
                return;
            }
            SetNativeUpdatePhase("Waiting for update approval…");
            var answer=ConfirmApproval(
                $"Installed launcher: {LauncherConstants.AppVersion}\n"
                +$"Available verified update: {update.Release.Tag}\n\n"
                +"Download and SHA-256 verify the new Windows launcher, then install it?\n"
                +"Only the installed custom launcher EXE at its EXISTING Windows path will be replaced; "
                +"the previous original EXE is retained for verified rollback.\n"
                +"Apollo/Sunshine registrations and services remain unchanged, preserving their launcher path. "
                +"The streamed launcher view may briefly restart.\n"
                +"Original retail clients, C:/F vaults and DELL data remain unchanged.",
                "Update native launcher",MessageBoxButton.YesNo,MessageBoxImage.Question);
            if(answer!=MessageBoxResult.Yes)
            {
                DownloadsLog.Text="Launcher update cancelled; no files changed.";return;
            }
            // Revalidate after the modal owner approval. A second updater
            // could have left a receipt while the confirmation was visible.
            var recheck=NativeUpdateRecovery.ReviewBeforeNewUpdate(
                Environment.ProcessPath);
            if(!recheck.CanBegin)
            {
                PresentBlockedNativeRecovery(recheck,false);
                return;
            }
            // A launcher self-update is NOT a staged server component.
            _stagedVerifiedThisSession=false;
            _stagedReleaseTag=null;
            _stagedFile=null;
            _stagedAsset=null;
            RefreshStagePackageReadiness();
            SetNativeUpdatePhase("Downloading and verifying…");
            DownloadsLog.Text="Downloading and checking SHA-256: "+update.Release.Tag;
            DownloadProgressBar.Value=0;
            var progress=new Progress<double>(p=>DownloadProgressBar.Value=p);
            var downloaded=await _releasesClient.DownloadVerifiedAsync(
                update.Asset,update.Release.Tag,progress,CancellationToken.None);
            // The SHA-verified download is not permission to ignore a newly
            // pending transaction. Reinspect before the first handoff effect.
            if(RoutePendingNativeRecoveryBeforeHandoff())return;
            _stagedFile=downloaded;
            _stagedAsset=update.Asset;
            SetNativeUpdatePhase("Verified — restarting launcher…");
            DownloadsLog.Text="SHA-256 verified. Updating this existing launcher in place; Apollo/Sunshine registrations unchanged. Preserving the previous EXE and restarting…";
            SelfUpdater.Begin(downloaded,update.Asset.Sha256!);
        }
        catch(Exception ex)
        {
            _releaseMetadataFresh=false;
            _latestNativeUpdate=null;
            // The helper has its own final preflight. If that rejects a
            // newly appeared receipt, retain guided recovery rather than a
            // generic failure modal. No automatic recovery or retry.
            if(RoutePendingNativeRecoveryBeforeHandoff())return;
            PresentRuntimeUpdates();
            Fail("Native launcher update refused",ex);
        }
        finally
        {
            _launcherUpdateBusy=false;
            RefreshNativeUpdateActionButtons();
            RefreshTransferControls();
            RefreshStreamingDuringNativeUpdate();
        }
    }

    // Hosted original WPF only: release selection through the real production
    // policy using synthetic in-memory metadata. No HTTP, download or install.
    internal void SetSyntheticNativeUpdateForQa(bool eligible,bool fresh=true)
    {
        const string tag="v0.3.17-native-preview";
        const string name="WoW-Retail-Singleplayer-Native-win-x64.exe";
        var asset=new ReleaseAsset(name,2_000_000,
            "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
                +tag+"/"+name,eligible?new string('a',64):null,"Launcher","Windows");
        _releases=new[]{new ProjectRelease(tag,"Synthetic published-release model",
            true,DateTimeOffset.UtcNow,"",new[]{asset})};
        _releaseMetadataFresh=fresh;
        PresentRuntimeUpdates();
    }

    // Hosted-only accepted feed with no releases, not a failed HTTP request.
    internal void SetSyntheticEmptyNativeFeedForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R223 hosted WPF only.");
        AcceptReleaseMetadata(++_releaseCheckEpoch,Array.Empty<ProjectRelease>());
        PresentRuntimeUpdates();
    }

    // Hosted WPF acceptance only: synthetic release metadata, no HTTP or download.
    internal void SetSyntheticReleaseForQa(bool validDigest,bool fresh=true)
    {
        const string tag="r174-synthetic-ui";
        const string name="synthetic-windows-server-package.zip";
        var asset=new ReleaseAsset(name,1024,
            "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
                +tag+"/"+name,
            validDigest?new string('a',64):null,"Server","Windows");
        var release=new ProjectRelease(tag,"Synthetic source only",false,
            DateTimeOffset.UtcNow,"",new[]{asset});
        _releases=new[]{release};
        _releaseMetadataFresh=fresh;
        ReleaseSelector.ItemsSource=_releases;
        ReleaseSelector.SelectedIndex=0;
        DownloadPlatform.SelectedIndex=0;
        FilterReleaseAssets();
        AssetsList.SelectedIndex=0;
        RefreshReleaseStageReview();
    }

    // Synthetic UI acceptance only. Uses the existing R177 in-memory server
    // fixture; does not initiate a connection or run service commands.
    internal void SetSyntheticServiceObservationForQa(string? state)
    {
        _serviceObservation=state is "running" or "stopped"
            ?new ServiceObservation(SelectedService(),Platform(ServerPlatform),
                UseSystemSudo.IsChecked==true,state,DateTimeOffset.UtcNow):null;
        _serviceObservationServerEpoch=_serverVerificationEpoch;
        RefreshServiceActionReadiness();
    }

    // Offline runner QA only: synthetic strings, no package file, credentials,
    // owner copy or remote connection. Closing skipStartup window never saves.
    internal void SetSyntheticServerStageForQa(bool verified,bool authenticated)
    {
        const string release="r177-synthetic";
        const string package="synthetic-server-ubuntu.zip";
        _settings.ServerHost="synthetic.example";
        _settings.ServerSshUser="synthetic";
        _settings.ServerSshPort=22;
        _settings.ServerPlatform="Linux";
        _settings.ServerSshKeyPath=@"C:\synthetic\private-key-test";
        _settings.ServerHostKeySha256="SHA256:"+new string('A',43);
        _settings.ServerRemoteDirectory="r177-private";
        ServerHost.Text=_settings.ServerHost;
        ServerUser.Text=_settings.ServerSshUser;
        ServerPort.Text="22";
        ServerKeyPath.Text=_settings.ServerSshKeyPath;
        ServerFingerprint.Text=_settings.ServerHostKeySha256;
        ServerStaging.Text=_settings.ServerRemoteDirectory;
        ServerPlatform.SelectedIndex=0;
        _stagedReleaseTag=release;
        _stagedAsset=new ReleaseAsset(package,1024,
            "https://github.com/WillDeVos/wow-retail-singleplayer/releases/download/"
               +release+"/"+package,
            new string('A',64),"Server","Linux");
        _stagedFile=Path.Combine(LocalSettings.Home,"packages",release,package);
        _stagedVerifiedThisSession=verified;
        _serverSessionVerified=authenticated;
        RefreshStagePackageReadiness();
    }

    internal void SetSyntheticConnectedServerForQa(bool withManagedServices)
    {
        _serverSessionVerified=true;
        _serverInspected=true;
        _serverScanError=null;
        _serverInventory=ServerInventoryProbe.ParseLinux(
            "os=Linux\narch=x86_64\ncpus=8\nfree=125G\n"+
            "world_process=not-seen\nbnet_process=not-seen\n"+
            "user_world="+(withManagedServices?"active":"not-found")+"\n"+
            "user_bnet=not-found\nsystem_world=not-found\nsystem_bnet=not-found\n"+
            "db_service=active\ndb_tools=found\n"+
            "world_binary=not-seen\nbnet_binary=not-seen\n");
        SetWizardStep(3);
        ServerInspectionTitle.Text=withManagedServices
            ? "Existing services detected":"Inspection complete - installation not confirmed";
        ServerInspectionSummary.Text="Synthetic QA data only - no SSH connection";
        ServerInspectionDetails.Text=_serverInventory.Summary();
        UpdateWizardOutcome();
    }

    internal void SetSyntheticInspectionErrorForQa()
    {
        _serverSessionVerified=true;
        _serverInspected=false;
        _serverInventory=null;
        _serverInventoryBusy=false;
        _serverScanError="synthetic-bash-inventory-failure";
        SetWizardStep(3);
    }

    internal void SetSyntheticStagingForQa(bool exists)
    {
        _stagingCheckBusy=false;
        _stagingReady=exists;
        _stagingCheckCompleted=true;
        UpdateWizardOutcome();
    }

    internal void SetWizardForQa(int step) => SetWizardStep(step);

    // Hosted, synthetic-only fixtures: never send SSH, download a package or
    // persist a server credential. Read-only path parsing is the real policy.
    internal void SetSyntheticCustomInstallForQa(string flags)
    {
        _customInstallFinding=ServerCustomInstallProbe.Parse(flags);
        WizardCustomInstallStatus.Text=_customInstallFinding.Summary();
        UpdateWizardOutcome();
    }
    internal bool FolderStillUncheckedForQa=>!_stagingCheckBusy&&!_stagingReady&&!_stagingCheckCompleted;

    internal bool VerifySyntheticSetupReadContextForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Hosted WPF only.");
        SetSyntheticServerStageForQa(false,true);
        SetSyntheticConnectedServerForQa(false);
        SetSyntheticStagingForQa(true);
        SetWizardStep(5);
        var epoch=_serverVerificationEpoch;
        var folderEpoch=_stagingSelectionEpoch;
        var folder=ServerStaging.Text.Trim();
        var initiallyCurrent=InventoryReadCurrent(epoch)
            &&StagingReadCurrent(epoch,folderEpoch,folder)
            &&WizardReadyOperationalStatus.Text.Contains("Database tools: found")
            &&WizardReadyOperationalStatus.Text.Contains("Schemas and migrations: not verified")
            &&WizardReadyOperationalStatus.Text.Contains("Private folder: checked");
        ServerStaging.Text="synthetic-alternate-folder";
        ServerStaging.Text=folder;
        var folderInvalidated=InventoryReadCurrent(epoch)
            &&!StagingReadCurrent(epoch,folderEpoch,folder)
            &&!_stagingReady&&!_stagingCheckCompleted;
        ServerHost.Text="changed.example.invalid";
        ServerHost.Text="synthetic.example";
        RefreshServerSetupDashboard();
        return initiallyCurrent&&folderInvalidated&&!InventoryReadCurrent(epoch)
            &&!StagingReadCurrent(epoch,folderEpoch,folder)
            &&WizardReadyOperationalStatus.Text.Contains("Connection: verify SSH")
            &&!WizardReadyOperationalStatus.Text.Contains("Database tools: found")
            &&!WizardReadyOperationalStatus.Text.Contains("Private folder: checked");
    }

    internal void SetSyntheticServerPackageFeedStaleForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")
            throw new InvalidOperationException("Hosted WPF only.");
        _releaseMetadataFresh=false;
        RefreshReleaseStageReview();
    }
    internal void SetSyntheticLinuxReleasesForQa()
    {
        const string tag="r207-synthetic";
        var assets=new[]{
            new ReleaseAsset("COPYING",12,"",null,"Other","Universal"),
            new ReleaseAsset("launcher-win-x64.exe",300,"",null,"Launcher","Windows"),
            new ReleaseAsset("server-runtime-ubuntu-71240.zip",1200,"",
                new string('a',64),"Server","Linux")
        };
        _releases=new[]{new ProjectRelease(tag,"Synthetic source only",false,
            DateTimeOffset.UtcNow,"",assets)};
        _releaseMetadataFresh=true;
        ReleaseSelector.ItemsSource=_releases;
        ReleaseSelector.SelectedIndex=0;
        FilterReleaseAssets();
    }
    internal void OpenFingerprintForQa() => OpenFingerprintVerification(this,new RoutedEventArgs());
    internal void OpenAdvancedForQa() => ToggleServerAdvanced(this,new RoutedEventArgs());

    private static readonly string[] WizardTitles={
        "Step 1 of 6 - Server details",
        "Step 2 of 6 - Verify server identity",
        "Step 3 of 6 - Secure SSH sign-in",
        "Step 4 of 6 - Inspect your server",
        "Step 5 of 6 - Prepare your server workspace",
        "Step 6 of 6 - Review readiness"
    };
    private static readonly string[] WizardDescriptions={
        "Choose the Linux or Windows computer that will host your game.",
        "Verify that the SSH server belongs to you.",
        "Create or use your private SSH key securely.",
        "We inspect known tools and services read-only. You can retry if needed.",
        "Check the existing private folder and create it only with approval.",
        "See what is ready now and what must wait for compatible server software."
    };
    private string WizardEndpoint() => ServerHost.Text.Trim()+"|"+ServerPort.Text.Trim()
        +"|"+ServerUser.Text.Trim()+"|"+Platform(ServerPlatform);

    private void InitializeServerWizard()
    {
        var existingKey=File.Exists(ServerKeyPath.Text.Trim());
        var hasIdentity=ServerFingerprint.Text.StartsWith("SHA256:",StringComparison.Ordinal)
            && !string.IsNullOrWhiteSpace(ServerHost.Text);
        SetWizardStep(existingKey && hasIdentity?3:
            !string.IsNullOrWhiteSpace(ServerHost.Text)?1:0);
    }

    private void UpdateWizardOutcome()
    {
        if(WizardNextButton is null || WizardPreparedStatus is null) return;
        WizardNextButton.IsEnabled=true;
        WizardScanFailureActions.Visibility=Visibility.Collapsed;
        WizardReconnectButton.Visibility=Visibility.Collapsed;
        if(WizardCustomInstallPanel is not null)
        {
            // A failed or skipped standard scan does not prevent the existing
            // bounded folder check. The actual request still requires pinned SSH.
            WizardCustomInstallPanel.Visibility=_wizardStep==3 && _serverSessionVerified
                && !_serverInventoryBusy && Platform(ServerPlatform)=="Linux"
                ?Visibility.Visible:Visibility.Collapsed;
            WizardCustomInstallButton.IsEnabled=!_customInstallBusy && _serverSessionVerified
                && Platform(ServerPlatform)=="Linux"
                &&ServerCustomInstallProbe.TryCommand(WizardCustomInstallPath.Text,out _,out _);
        }
        WizardNextButton.Visibility=Visibility.Visible;
        if(_wizardStep==3)
        {
            if(!_serverSessionVerified)
            {
                WizardReconnectButton.Visibility=Visibility.Visible;
                WizardNextButton.Visibility=Visibility.Collapsed;
                ServerInspectionTitle.Text="First, verify your SSH connection";
                ServerInspectionSummary.Text="Your configured server must authenticate before we can inspect it.";
            }
            else if(_serverInventoryBusy)
            {
                WizardNextButton.Visibility=Visibility.Collapsed;
                ServerInspectionTitle.Text="Inspecting the connected server";
                ServerInspectionSummary.Text="Checking standard Linux services and tools. No files are changed.";
            }
            else if(!_serverInspected)
            {
                WizardNextButton.Visibility=Visibility.Collapsed;
                WizardScanFailureActions.Visibility=Visibility.Visible;
                ServerInspectionTitle.Text="Inspection needs another attempt";
                ServerInspectionSummary.Text=string.IsNullOrEmpty(_serverScanError)
                    ?"SSH works. Run the read-only inspection for this connection, or continue with manual preparation."
                    :"SSH works. The server check failed, but your connection is safe. Retry or continue with manual preparation.";
            }
            else
                WizardNextButton.Content=Platform(ServerPlatform)=="Linux"
                    ?"Review setup choices":"Continue to server preparation";
        }
        else if(_wizardStep==4)
        {
            WizardNextButton.Content=_serverInventory?.ManagedServiceDetected==true
                ? "Review discovered server readiness"
                : _stagingReady?"Continue to readiness":"Prepare private folder";
            WizardNextButton.IsEnabled=!_stagingCheckBusy;
            WizardPrepareTitle.Text=_serverInventory?.ManagedServiceDetected==true
                ? "Existing server services found"
                : "Prepare a private server workspace";
            WizardPrepareExplanation.Text=_serverInventory?.ManagedServiceDetected==true
                ? "Known server services were detected. We will not overwrite them. Review your readiness before performing other server operations."
                : "Choose the folder for future verified server packages. If it already exists, we will reuse it without changing anything.";
            WizardCheckStagingButton.Visibility=_serverInventory?.ManagedServiceDetected==true
                ? Visibility.Collapsed:Visibility.Visible;
        }
        else if(_wizardStep==5)
        {
            WizardNextButton.Content="Save SSH connection and finish";
            WizardReadyToolsButton.IsEnabled=CurrentServerMatchesVerifiedSession();
            WizardReadyPrepareFolderButton.Visibility=Platform(ServerPlatform)=="Linux"
                ?Visibility.Visible:Visibility.Collapsed;
            WizardReadyPrepareFolderButton.IsEnabled=CurrentServerMatchesVerifiedSession()
                &&!_stagingCheckBusy;
            WizardReadyPrepareFolderButton.Content=_stagingReady
                ?"Review private folder (optional)":"Prepare private folder (optional)";
            WizardReadyHost.Text=_serverSessionVerified
                ?"SSH: authenticated in this session"
                :"SSH: connection not verified in this session";
            WizardReadyScan.Text=_serverInspected
                ? _serverInventory?.ManagedServiceDetected==true
                    ? "Inspection: managed server services detected"
                    : "Inspection: checked common locations; other installations may exist"
                : "Inspection: skipped after a recoverable error (not verified)";
            WizardReadyFolder.Text=_stagingReady
                ? "Private staging folder: present and reusable"
                : _serverInventory?.ManagedServiceDetected==true
                    ? "Existing server: untouched; no staging folder required for inspection"
                    : _stagingCheckCompleted
                    ? "Private staging folder: not yet prepared"
                    : "Private staging folder: not checked (optional until a package is ready)";
            ServerCompatibilityNotice.Text=ServerLinuxReleasePolicy.ClientCompatibility(
                _selectedCopy?.Version,LauncherConstants.PinnedServerClientBuild);
            WizardReadyCustomStatus.Text=_customInstallFinding?.Summary()??
                "TrinityCore installation in a custom directory: not checked. Standard inspection does NOT prove absence.";
            WizardReadyCustomButton.Visibility=_serverSessionVerified
                && Platform(ServerPlatform)=="Linux" && _serverInventory?.ManagedServiceDetected!=true
                ?Visibility.Visible:Visibility.Collapsed;
            WizardReadyNext.Text=_serverInventory?.ManagedServiceDetected==true
                ?"SSH connection saved. Existing managed services were detected, but their build and login compatibility require independent verification. You may finish setup without downloading anything."
                :"TrinityCore server software is NOT confirmed installed. Start by finding an existing installation. If you need a new server, check installer availability. Saving SSH does not install software or create a player account.";
            if(Platform(ServerPlatform)=="Linux")
                WizardReadyNext.Text+="\nNo private folder needs to be created just to review installer availability or inspect an existing installation.\n"+ServerLinuxReleasePolicy.GuidedPackageStatus(
                    _releases.SelectMany(r=>r.Assets).Count(ServerLinuxReleasePolicy.IsLinux71240Candidate),
                    _releaseMetadataFresh);
            if(CurrentServerMatchesVerifiedSession()&&_serverInspected&&_serverInventory is {Platform:"Linux"} inventory)
                WizardReadyNext.Text+="\n"+inventory.InstallPreparationSummary();
        }
        else
            WizardNextButton.Content=_wizardStep switch{
                0=>"Continue to SSH identity",
                1=>"Fingerprint verified - Continue",
                2=>"Connect securely",
                _=>"Continue"
            };
        RefreshServerSetupDashboard();
    }

    private void SetWizardStep(int step)
    {
        var previousStep=_wizardStep;
        var wasAdvanced=_advancedServerOpen;
        var wasFingerprint=_fingerprintPanelOpen;
        _wizardStep=Math.Clamp(step,0,5);
        if(_wizardStep<3)_optionalFolderJourney=false;
        ServerWizardTitle.Text=_wizardStep>=3?"Set up your private server":"Connect your private server";
        WizardStepLabel.Text=WizardTitles[_wizardStep];
        WizardStepDescription.Text=WizardDescriptions[_wizardStep];
        WizardProgress.Maximum=6;
        WizardProgress.Value=_wizardStep+1;
        WizardConnectionPanel.Visibility=_wizardStep==0?Visibility.Visible:Visibility.Collapsed;
        WizardIdentityPanel.Visibility=_wizardStep==1?Visibility.Visible:Visibility.Collapsed;
        WizardFingerprintPanel.Visibility=Visibility.Collapsed;
        _fingerprintPanelOpen=false;
        WizardSignInPanel.Visibility=_wizardStep==2?Visibility.Visible:Visibility.Collapsed;
        WizardVerifyPanel.Visibility=_wizardStep==3?Visibility.Visible:Visibility.Collapsed;
        WizardPreparePanel.Visibility=_wizardStep==4?Visibility.Visible:Visibility.Collapsed;
        WizardReadyPanel.Visibility=_wizardStep==5?Visibility.Visible:Visibility.Collapsed;
        WizardAdvancedPanel.Visibility=Visibility.Collapsed;
        ResetInstanceReadinessView();
        _advancedServerOpen=false;
        WizardAdvancedButton.Visibility=Visibility.Collapsed;
        WizardBackButton.Visibility=Visibility.Visible;
        WizardBackButton.IsEnabled=_wizardStep>0;
        WizardNextButton.Visibility=Visibility.Visible;
        WizardTrustedButton.Visibility=_wizardStep==1
            ? Visibility.Visible:Visibility.Collapsed;
        WizardConnectionSummary.Text=_serverSessionVerified
            ?"SSH authenticated successfully. Your details are saved."
            :"SSH connection has not yet been verified.";
        UpdateWizardOutcome();
        RefreshStagePackageReadiness();
        RefreshServiceActionReadiness();
        RefreshServerStepFocusCue();
        // An old long localized page can leave the next shorter page
        // scrolled down. Reset only on actual page/mode transitions; a
        // same-step recheck never disrupts reading position or focus.
        if(LauncherWizardTransitionPolicy.ResetViewport(
            previousStep,_wizardStep,wasAdvanced,wasFingerprint))
            WizardPanelViewport.ScrollToVerticalOffset(0);
        ScheduleWizardFocusRecovery();
        ScheduleInitialServerAddressReveal();
    }

    private void OpenFingerprintVerification(object sender,RoutedEventArgs e)
    {
        if(_wizardStep!=1) return;
        _fingerprintPanelOpen=true;
        WizardFirstUseConfirmed.IsChecked=false;
        WizardIdentityPanel.Visibility=Visibility.Collapsed;
        WizardFingerprintPanel.Visibility=Visibility.Visible;
        WizardTrustedObserved.Text=WizardObservedFingerprint.Text;
        WizardTrustedButton.Visibility=Visibility.Collapsed;
        WizardStepLabel.Text="Step 2 of 4 — Independently verify";
        WizardStepDescription.Text="Compare the server host key through a trusted channel";
        RefreshServerStepFocusCue();
    }

    private void CloseFingerprintVerification(object sender,RoutedEventArgs e)
        => SetWizardStep(1);

    private void OpenReadyServerTools(object sender,RoutedEventArgs e)
    {
        if(_wizardStep!=5||_advancedServerOpen||!CurrentServerMatchesVerifiedSession())return;
        ToggleServerAdvanced(sender,e);
        ServerAdvancedExpander.IsExpanded=true;
        RefreshServiceActionReadiness();
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem==ServersTab&&_advancedServerOpen&&AllTasksOverlay.Visibility!=Visibility.Visible)
                FocusAndReveal(WizardToolsReturnButton);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private void ToggleServerAdvanced(object sender,RoutedEventArgs e)
    {
        if(_advancedServerOpen&&InstanceReadinessPanel.Visibility==Visibility.Visible)
        {
            CloseInstanceReadiness(sender,e);
            return;
        }
        ResetInstanceReadinessView();
        _advancedServerOpen=!_advancedServerOpen;
        WizardConnectionPanel.Visibility=Visibility.Collapsed;
        WizardIdentityPanel.Visibility=Visibility.Collapsed;
        WizardFingerprintPanel.Visibility=Visibility.Collapsed;
        WizardSignInPanel.Visibility=Visibility.Collapsed;
        WizardVerifyPanel.Visibility=Visibility.Collapsed;
        WizardPreparePanel.Visibility=Visibility.Collapsed;
        WizardReadyPanel.Visibility=Visibility.Collapsed;
        WizardAdvancedPanel.Visibility=_advancedServerOpen?Visibility.Visible:Visibility.Collapsed;
        WizardBackButton.Visibility=_advancedServerOpen?Visibility.Collapsed:Visibility.Visible;
        WizardNextButton.Visibility=_advancedServerOpen?Visibility.Collapsed:Visibility.Visible;
        WizardTrustedButton.Visibility=Visibility.Collapsed;
        WizardAdvancedButton.Visibility=Visibility.Collapsed;
        WizardStepLabel.Text=_advancedServerOpen?"Optional server tools":WizardTitles[_wizardStep];
        WizardStepDescription.Text=_advancedServerOpen?"Optional server operations":WizardDescriptions[_wizardStep];
        if(!_advancedServerOpen)SetWizardStep(_wizardStep);
        else
        {
            RefreshInstanceReadinessView();
            WizardPanelViewport.ScrollToVerticalOffset(0);
        }
        RefreshServerStepFocusCue();
        ScheduleWizardFocusRecovery();
    }

    private async void OpenSshConsole(object sender,RoutedEventArgs e)
    {
        try
        {
            if (!_serverSessionVerified)
            {
                MainTabs.SelectedItem=ServersTab;
                WizardFeedback.Text="Test your pinned-key SSH connection before opening the console.";
                Status("SSH console: connect your server securely first.");
                return;
            }
            var profile=ReadRemoteProfile();
            MainTabs.SelectedItem=ConsoleTab;
            if(ConsoleTab.Content is not SshConsolePanel console)
                throw new InvalidOperationException("The embedded SSH console is unavailable.");
            await console.ConnectToAsync(profile);
        }
        catch(Exception ex)
        {
            var failure=SshFailureSummary.Describe(ex);
            Status("SSH console: "+failure.Code);
            MainTabs.SelectedItem=ServersTab;
            WizardFeedback.Text="SSH console not ready ("+failure.Code+"). "+failure.Guidance;
        }
    }

    private void WizardBack(object sender,RoutedEventArgs e)
    {
        if(_fingerprintPanelOpen){SetWizardStep(1);return;}
        if(_optionalFolderJourney&&_wizardStep==4)
        {
            SetWizardStep(5);
            WizardFeedback.Text="Returned to setup choices. No folder action requested.";
            return;
        }
        if(_optionalFolderJourney&&_wizardStep==5)
        {
            SetWizardStep(3);
            WizardFeedback.Text="Returned to existing installation inspection.";
            return;
        }
        if(_wizardStep>0) SetWizardStep(_wizardStep-1);
        WizardFeedback.Text="You can review and correct the previous step.";
    }

    private void CopyLinuxFingerprintCommand(object sender,RoutedEventArgs e)
    {
        Clipboard.SetText("for key in /etc/ssh/ssh_host_*_key.pub; do ssh-keygen -lf \"$key\"; done");
        WizardFeedback.Text="Command copied. Run it on the trusted Linux server console, and compare the SHA256 fingerprint for the corresponding host key.";
    }

    private void WizardNext(object sender,RoutedEventArgs e)
    {
        try
        {
            if(_wizardStep==0)
            {
                var target=ReadRemoteProfile(requireKey:false,requirePinnedFingerprint:false);
                var endpoint=WizardEndpoint();
                if(_observedEndpoint!=endpoint)
                {
                    _serverSessionVerified=false;
                    _serverInspected=false;
                    _serverInventory=null;
                    _stagingReady=false;
                    _stagingCheckCompleted=false;
                    _serverSetupReviewed=false;
                    _serverScanError=null;
                    _observedEndpoint=null;
                    WizardObservedFingerprint.Text="Select Read fingerprint to begin.";
                    WizardFingerprintConfirmed.IsChecked=false;
                    WizardFirstUseConfirmed.IsChecked=false;
                    // Do not carry a previous server's trusted identity to a new endpoint.
                    if(!string.Equals(_settings.ServerHost,target.Host,StringComparison.OrdinalIgnoreCase)
                       || _settings.ServerSshPort!=target.Port
                       || !string.Equals(_settings.ServerSshUser,target.User,StringComparison.Ordinal))
                        ServerFingerprint.Clear();
                }
                SaveSettings();
                SetWizardStep(1);
                WizardFeedback.Text="Detecting server identity; choose explicit first-use trust or independently verify.";
                ReadHostFingerprint(sender,e);
            }
            else if(_wizardStep==1)
            {
                var pinned=ServerFingerprint.Text.Trim();
                if(_hostKeyChanged)
                    throw new InvalidOperationException("The saved SSH host key has changed. Check the real server before making any new trust decision.");
                if(_observedEndpoint!=WizardEndpoint() ||
                   !WizardObservedFingerprint.Text.StartsWith("SHA256:",StringComparison.Ordinal))
                    throw new InvalidOperationException("The server identity has not been read yet. Use Read server identity.");
                if(_fingerprintPanelOpen && WizardFingerprintConfirmed.IsChecked==true)
                {
                    if(!string.Equals(pinned,WizardObservedFingerprint.Text,StringComparison.Ordinal))
                        throw new InvalidOperationException("The trusted fingerprint does not match the observed host key.");
                    _settings.ServerHostTrustMethod="independently-verified";
                }
                else
                {
                    if((_fingerprintPanelOpen || WizardFingerprintConfirmed.IsChecked!=true) &&
                       WizardFirstUseConfirmed.IsChecked!=true)
                        throw new InvalidOperationException("Choose Trust this private server or verify its fingerprint independently.");
                    if(WizardFirstUseConfirmed.IsChecked==true)
                    {
                        ServerFingerprint.Text=WizardObservedFingerprint.Text;
                        _settings.ServerHostTrustMethod="explicit-trust-on-first-use";
                    }
                }
                SaveSettings();
                SetWizardStep(2);
                WizardFeedback.Text="Identity confirmed. Enter your one-time password, or select an existing SSH key.";
            }
            else if(_wizardStep==2)
            {
                if(File.Exists(ServerKeyPath.Text.Trim()))
                {
                    SetWizardStep(3);
                    WizardFeedback.Text="Existing SSH key selected. Test the connection to verify it.";
                }
                else if(string.IsNullOrEmpty(ServerLoginPassword.Password))
                    throw new InvalidOperationException("Enter your server's SSH login password. It will be used only for the first connection.");
                else BootstrapSshKey(sender,e);
            }
            else if(_wizardStep==3)
            {
                if(!_serverSessionVerified)
                    WizardFeedback.Text="Verify SSH first. Nothing has been changed on the server.";
                else if(_serverInspected)
                {
                    if(Platform(ServerPlatform)=="Linux")
                    {
                        ReviewLinuxSetupChoices("Inspection reviewed. Choose existing installation, installer availability, or optional folder preparation.");
                        return;
                    }
                    SetWizardStep(4);
                    WizardFeedback.Text="Next: confirm or safely prepare your private staging folder.";
                    _=CheckWizardStagingAsync();
                }
                else
                    WizardFeedback.Text="Complete the read-only inspection or choose Continue without inspection.";
            }
            else if(_wizardStep==4)
            {
                if(!_serverSessionVerified)
                {
                    WizardFeedback.Text="Reconnect over pinned SSH before preparing the server.";
                    return;
                }
                SaveSettings();
                if(_serverInventory?.ManagedServiceDetected==true || _stagingReady)
                {
                    SetWizardStep(5);
                    WizardFeedback.Text="Readiness summarized. No running server files were changed.";
                }
                else
                    PrepareServerWorkspace(sender,e);
            }
            else if(_wizardStep==5)
            {
                _serverSetupReviewed=true;
                SaveSettings();
                RefreshSetupGuide();
                MainTabs.SelectedItem=OverviewTab;
                WizardFeedback.Text="Verified SSH connection saved. TrinityCore installation and gameplay compatibility remain separate.";
                Status("SSH connection saved; server installation and 71240 login not confirmed.");
            }
        }
        catch(Exception ex)
        {
            WizardFeedback.Text=ex.Message;
            Status("Server setup: "+ex.Message);
        }
    }

    private void CustomInstallPathChanged(object sender,TextChangedEventArgs e)
    {
        ++_customInstallEpoch;
        _customInstallFinding=null;
        if(WizardCustomInstallStatus is null || WizardCustomInstallButton is null)return;
        WizardCustomInstallStatus.Text="Path not checked. Inspect one absolute Linux directory read-only.";
        RefreshServerSetupDashboard();
        var valid=ServerCustomInstallProbe.TryCommand(
            WizardCustomInstallPath.Text,out _,out _);
        WizardCustomInstallButton.IsEnabled=valid && _serverSessionVerified
            && !_customInstallBusy && Platform(ServerPlatform)=="Linux";
    }

    private async void InspectCustomInstall(object sender,RoutedEventArgs e)
    {
        if(_customInstallBusy)return;
        var path=WizardCustomInstallPath.Text.Trim();
        if(!_serverSessionVerified || !CurrentServerMatchesVerifiedSession()
           || Platform(ServerPlatform)!="Linux")
        {
            WizardCustomInstallStatus.Text="Reverify the same pinned SSH identity before a custom Linux check.";
            return;
        }
        if(!ServerCustomInstallProbe.TryCommand(path,out var command,out var reason))
        {
            WizardCustomInstallStatus.Text=reason;
            return;
        }
        var identityEpoch=_serverVerificationEpoch;
        var pathEpoch=++_customInstallEpoch;
        _customInstallBusy=true;
        WizardCustomInstallStatus.Text="Checking only the specified directory, without sudo or writes...";
        UpdateWizardOutcome();
        try
        {
            var response=await _remote.CommandAsync(ReadRemoteProfile(),command,
                CancellationToken.None);
            // Do not display stale results after editing identity or path.
            if(identityEpoch!=_serverVerificationEpoch || pathEpoch!=_customInstallEpoch
               || !CurrentServerMatchesVerifiedSession()
               || !string.Equals(path,WizardCustomInstallPath.Text.Trim(),
                    StringComparison.Ordinal))return;
            _customInstallFinding=ServerCustomInstallProbe.Parse(response);
            WizardCustomInstallStatus.Text=_customInstallFinding.Summary();
            WizardFeedback.Text="Custom Linux location inspected read-only. No install or service action.";
        }
        catch(Exception ex)
        {
            if(identityEpoch!=_serverVerificationEpoch || pathEpoch!=_customInstallEpoch)return;
            var issue=SshFailureSummary.Describe(ex);
            WizardCustomInstallStatus.Text="Read-only check failed ("+issue.Code+
                "). SSH can remain connected; retry the directory or finish setup.";
        }
        finally
        {
            _customInstallBusy=false;
            UpdateWizardOutcome();
        }
    }

    private void OpenCustomDiscoveryFromReady(object sender,RoutedEventArgs e)
    {
        SetWizardStep(3);
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=ServersTab||_wizardStep!=3)return;
            Control target=WizardCustomInstallPanel.IsVisible?WizardCustomInstallPath:
                WizardReconnectButton.IsVisible?WizardReconnectButton:
                WizardRetryInspectionButton.IsVisible?WizardRetryInspectionButton:WizardNextButton;
            if(target.IsVisible&&target.IsEnabled)FocusAndReveal(target);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
    }

    private readonly SshFirstRun _sshFirstRun = new();

    private RemoteProfile ReadRemoteProfile(bool requireKey=true,
        bool requirePinnedFingerprint=true)
    {
        if (!int.TryParse(ServerPort.Text,out var port))
            throw new InvalidOperationException("SSH port must be a number.");
        var profile=new RemoteProfile(ServerHost.Text.Trim(),port,ServerUser.Text.Trim(),
            Platform(ServerPlatform),ServerStaging.Text.Trim(),ServerKeyPath.Text.Trim(),
            ServerFingerprint.Text.Trim());
        RemoteServer.ValidateTarget(profile,requirePinnedFingerprint);
        if (requireKey) RemoteServer.Validate(profile);
        return profile;
    }

    private async void ReadHostFingerprint(object sender,RoutedEventArgs e)
    {
        try
        {
            var target=ReadRemoteProfile(requireKey:false,requirePinnedFingerprint:false);
            ServerLog.Text="Reading untrusted SSH server host fingerprint (no login password sent)…";
            var observed=await SshFirstRun.PreviewFingerprintAsync(target,CancellationToken.None);
            _observedEndpoint=WizardEndpoint();
            WizardObservedFingerprint.Text=observed;
            WizardFingerprintConfirmed.IsChecked=false;
            WizardFirstUseConfirmed.IsChecked=false;
            _hostKeyChanged=!string.IsNullOrWhiteSpace(_settings.ServerHostKeySha256)
                && string.Equals(_settings.ServerHost,target.Host,StringComparison.OrdinalIgnoreCase)
                && _settings.ServerSshPort==target.Port
                && !string.Equals(_settings.ServerHostKeySha256,observed,StringComparison.Ordinal);
            if(_hostKeyChanged)
            {
                WizardFeedback.Text="WARNING: The saved SSH host key differs from the server. Connection is blocked. Inspect this change independently.";
                return;
            }
            WizardFeedback.Text="Fingerprint received. Independently confirm it using the server console before continuing.";
            ServerLog.Text="Server presented fingerprint: "+observed+"\n\n"
                +"IMPORTANT: Independently verify it with the server owner before typing it in "
                +"the Pinned fingerprint box. This preview alone does NOT prove the server identity. "
                +"On Linux, ask the server administrator to compare the correct host-key "
                +"public file with ssh-keygen -lf; the SSH key algorithm must match.";
        }
        catch(Exception ex)
        {
            var failure=SshFailureSummary.Describe(ex);
            WizardFeedback.Text="Could not read SSH fingerprint ("+failure.Code+"). "+failure.Guidance;
            ServerLog.Text=WizardFeedback.Text;
        }
    }

    private async void InspectExistingServer(object sender,RoutedEventArgs e)
        => await InspectExistingServerAsync();

    private async Task InspectExistingServerAsync()
    {
        if(_serverInventoryBusy) return;
        if(!CurrentServerMatchesVerifiedSession())
        {
            SetWizardStep(3);
            WizardFeedback.Text="Verify SSH before running the read-only inspection.";
            return;
        }
        var identityEpoch=_serverVerificationEpoch;
        try
        {
            _serverInventoryBusy=true;
            _serverScanError=null;
            _serverInspected=false;
            _serverInventory=null;
            ServerInspectionTitle.Text="Inspecting the connected server";
            ServerInspectionSummary.Text="Reading known Linux processes, services and available disk space.";
            ServerInspectionDetails.Text="This check is read-only and needs no sudo permission.";
            UpdateWizardOutcome();
            var inventory=await ServerInventoryProbe.InspectAsync(
                _remote,ReadRemoteProfile(),CancellationToken.None);
            if(!InventoryReadCurrent(identityEpoch))return;
            _serverInventory=inventory;
            _serverInspected=true;
            ServerInspectionTitle.Text=inventory.ManagedServiceDetected
                ?"Existing server services detected"
                :"Inspection complete - installation not confirmed";
            ServerInspectionDetails.Text=inventory.Summary();
            ServerInspectionSummary.Text=inventory.Platform=="Linux"
                ? $"Linux {inventory.Architecture} | {inventory.CpuCount} CPUs | "+
                  $"Free: {inventory.HomeDiskFree} | "+
                  $"World: {inventory.WorldProcess} | Database: {inventory.DatabaseService}"
                : $"Windows | {inventory.Os} | Detailed discovery not yet available";
            WizardFeedback.Foreground=(Brush)Application.Current.Resources["Green"];
            WizardFeedback.Text="Inspection completed. Next: review the server workspace.";
            Status("Read-only server inspection complete. No services or files changed.");
            RefreshSetupGuide();
        }
        catch(Exception ex)
        {
            if(!InventoryReadCurrent(identityEpoch))return;
            var failure=SshFailureSummary.Describe(ex);
            _serverScanError=failure.Code;
            _serverInspected=false;
            _serverInventory=null;
            ServerInspectionTitle.Text="Inspection needs another attempt";
            ServerInspectionSummary.Text="SSH is connected. A command in the optional read-only check failed.";
            ServerInspectionDetails.Text=
                "Nothing was changed on your Linux server. Choose Retry server inspection. "+
                "If the issue persists, Continue without inspection prepares only your safe private folder.";
            // Store only the fixed nonsecret category. Never echo SSH exception text.
            ServerLog.Text="Read-only server inspection ("+failure.Code+"): "+failure.Guidance;
            WizardFeedback.Foreground=Brushes.Salmon;
            WizardFeedback.Text="Could not inspect the server. Retry or continue manually.";
            Status("SSH connected; optional inspection did not complete.");
            RefreshSetupGuide();
        }
        finally
        {
            _serverInventoryBusy=false;
            UpdateWizardOutcome();
        }
    }

    private void SkipServerInspection(object sender,RoutedEventArgs e)
    {
        if(!_serverSessionVerified || _serverInspected) return;
        if(Platform(ServerPlatform)=="Linux")
        {
            ReviewLinuxSetupChoices("Inspection skipped. Server installation is unverified. You can still check an existing folder or review installer availability.");
            return;
        }
        SetWizardStep(4);
        WizardFeedback.Foreground=(Brush)Application.Current.Resources["Gold"];
        WizardFeedback.Text="Skipped the optional scan. The server installation is unverified.";
        _=CheckWizardStagingAsync();
    }

    private void StagingFolderChanged(object sender,TextChangedEventArgs e)
    {
        ++_stagingSelectionEpoch;
        if(WizardPreparedStatus is null || WizardNextButton is null) return;
        _stagingReady=false;
        _stagingCheckCompleted=false;
        _serverSetupReviewed=false;
        WizardPreparedStatus.Text="Folder selection changed. A safe read-only check is needed.";
        if(_wizardStep==4||_wizardStep==5) UpdateWizardOutcome();
        RefreshServerSetupDashboard();
        RefreshStagePackageReadiness();
    }

    private async void CheckWizardStaging(object sender,RoutedEventArgs e)
        => await CheckWizardStagingAsync();

    private async Task CheckWizardStagingAsync()
    {
        if(!CurrentServerMatchesVerifiedSession() || _stagingCheckBusy) return;
        var identityEpoch=_serverVerificationEpoch;
        var folderEpoch=_stagingSelectionEpoch;
        var folder=ServerStaging.Text.Trim();
        try
        {
            _stagingCheckBusy=true;
            WizardPreparedStatus.Text="Checking the selected remote folder (read-only SFTP)...";
            UpdateWizardOutcome();
            var found=await _remote.StagingFolderExistsAsync(
                ReadRemoteProfile(),CancellationToken.None);
            if(!StagingReadCurrent(identityEpoch,folderEpoch,folder))return;
            _stagingReady=found;
            _stagingCheckCompleted=true;
            WizardPreparedStatus.Text=found
                ? "This folder already exists. It will be reused; nothing needs copying or creating."
                : "This folder does not exist yet. The next step can create it safely, with approval.";
            WizardFeedback.Foreground=(Brush)Application.Current.Resources["Green"];
            WizardFeedback.Text=found
                ? "Existing staging folder recognized; no remote changes."
                : "No existing staging folder at this name. Creation is optional and requires confirmation.";
        }
        catch(Exception ex)
        {
            if(!StagingReadCurrent(identityEpoch,folderEpoch,folder))return;
            _stagingReady=false;
            _stagingCheckCompleted=false;
            WizardPreparedStatus.Text="Unable to check the folder automatically. "+
                "You can retry or choose Prepare private folder; existing folders will not be overwritten.";
            WizardFeedback.Foreground=Brushes.Salmon;
            WizardFeedback.Text="Read-only staging check did not complete.";
            var issue=SshFailureSummary.Describe(ex);
            ServerLog.Text="Staging folder read-only check ("+issue.Code+"): "+issue.Guidance;
        }
        finally
        {
            _stagingCheckBusy=false;
            UpdateWizardOutcome();
        }
    }

    private async void PrepareServerWorkspace(object sender,RoutedEventArgs e)
    {
        if(!_serverSessionVerified)
        {
            WizardFeedback.Text="Verify SSH before preparing the server.";
            return;
        }
        if(_stagingCheckBusy) return;
        try
        {
            var profile=ReadRemoteProfile();
            if(_stagingReady)
            {
                SetWizardStep(5);
                return;
            }
            if(ConfirmApproval(
                "Prepare only the private staging folder '"+profile.RemoteDirectory+
                "' on "+profile.Host+"?\n\n"+
                "Running server files and databases stay untouched. "+
                "Existing folders will be reused without overwriting anything.",
                "Prepare server workspace",MessageBoxButton.YesNo,
                MessageBoxImage.Question)!=MessageBoxResult.Yes)
                return;
            _stagingCheckBusy=true;
            UpdateWizardOutcome();
            var result=await _remote.PrepareStagingFolderAsync(
                profile,CancellationToken.None);
            _stagingReady=true;
            _stagingCheckCompleted=true;
            WizardPreparedStatus.Text=result;
            WizardFeedback.Foreground=(Brush)Application.Current.Resources["Green"];
            WizardFeedback.Text="Private folder ready. Reviewing the next steps.";
            SaveSettings();
            SetWizardStep(5);
            Status("Private staging folder verified. Existing game services were not changed.");
        }
        catch(Exception ex)
        {
            WizardPreparedStatus.Text="The folder could not be prepared. "+
                "Check the path and SSH/SFTP permissions, then try again.";
            ServerLog.Text="Private staging operation: "+ex.Message;
            WizardFeedback.Foreground=Brushes.Salmon;
            WizardFeedback.Text="Staging did not complete. No game files or services were changed.";
        }
        finally
        {
            _stagingCheckBusy=false;
            UpdateWizardOutcome();
        }
    }

    private void OpenServerManagement(object sender,RoutedEventArgs e)
    {
        // Navigation only: never sign in or request a service action.
        if(!CurrentServerMatchesVerifiedSession())
        {
            OpenQuickServer(sender,e);
            WizardFeedback.Text="Review server identity and verify SSH first. No service request was sent.";
            return;
        }
        MainTabs.SelectedItem=ServersTab;
        if(!_advancedServerOpen)
        {
            SetWizardStep(3);
            ToggleServerAdvanced(sender,e);
        }
        ServerAdvancedExpander.IsExpanded=true;
        RefreshServiceActionReadiness();
        Dispatcher.BeginInvoke(new Action(()=>
        {
            if(MainTabs.SelectedItem!=ServersTab||!_advancedServerOpen
                ||AllTasksOverlay.Visibility==Visibility.Visible)return;
            // Do not focus a stale action after an identity edit or new request.
            RefreshServiceActionReadiness();
            Control target=InstanceReadinessButton.Visibility==Visibility.Visible
                ?InstanceReadinessButton
                :CurrentServerMatchesVerifiedSession()&&ServiceStatusButton.IsEnabled
                    ?ServiceStatusButton:ServerService;
            if(target.IsVisible&&target.IsEnabled)FocusAndReveal(target);
        }),System.Windows.Threading.DispatcherPriority.Loaded);
        Status(InstanceReadinessButton.Visibility==Visibility.Visible
            ?"Private instance ownership found. Review local readiness before managing services."
            :"Server service controls opened. Choose Check status separately.");
    }

    private async void BootstrapSshKey(object sender,RoutedEventArgs e)
    {
        // First-use key installation may take longer than controller edits.
        // Never bind its eventual success to a different SSH identity.
        var attempt=++_serverVerificationEpoch;
        _serverSessionVerified=false; // Previous proof cannot authorize requests during re-verification.
        ClearSetupEvidenceForNewVerification();
        InvalidateServiceObservation();
        RefreshPlayerFormReadiness();
        RefreshStagePackageReadiness();
        try
        {
            var target=ReadRemoteProfile(requireKey:false);
            var oneTimePassword=ServerLoginPassword.Password;
            if (string.IsNullOrEmpty(oneTimePassword))
                throw new InvalidOperationException("Enter the SSH account password for initial setup.");
            if (File.Exists(target.KeyPath))
                throw new InvalidOperationException("A private key is already configured. Test it first, "
                    +"or clear the key path to create a fresh dedicated launcher key.");
            var firstUse=_settings.ServerHostTrustMethod=="explicit-trust-on-first-use";
            if (ConfirmApproval(
                firstUse
                ? "You chose trust on first use for this private server. A network impersonator present now could capture your SSH password. The launcher will pin the observed SHA256 host key for all future connections.\n\nContinue with one-time password sign-in to "+target.Host+"?"
                : "This host key was independently verified. Connect to "+target.Host+" with its pinned SHA256 fingerprint?",
                "Confirm SSH server identity",MessageBoxButton.YesNo,
                MessageBoxImage.Warning)!=MessageBoxResult.Yes)
                return;
            ServerLog.Text="Connecting with one-time password, installing public key "
                +"and testing key-only login…";
            var generated=await _sshFirstRun.InstallKeyAsync(target,oneTimePassword,
                CancellationToken.None);
            if(attempt!=_serverVerificationEpoch)
            {
                ServerLog.Text="Earlier SSH key setup finished after the server identity changed. The generated key was not selected; review the original target before verifying again.";
                WizardFeedback.Text="SSH setup response is no longer current. Review server details and verify the connection again.";
                return;
            }
            ServerKeyPath.Text=generated;
            SaveSettings();
            ServerLog.Text="SSH key-based sign-in confirmed. New private key stored in "
                +"your protected local user folder. Future server operations use this key. "
                +"Your login password was NOT saved.";
            _serverSessionVerified=true;
            SetWizardStep(3);
            WizardFeedback.Foreground=(Brush)Application.Current.Resources["Green"];
            WizardFeedback.Text="Key-only SSH login verified. Your one-time password has not been saved.";
            ServerLoginPassword.Clear();
            ServerSudoPassword.Clear();
            RefreshSetupGuide();
            await InspectExistingServerAsync();
        }
        catch(Exception ex)
        {
            if(attempt!=_serverVerificationEpoch)return; // A newer endpoint owns the visible status.
            WizardFeedback.Foreground=Brushes.Salmon;
            if(ex is ArgumentOutOfRangeException)
                WizardFeedback.Text="SSH permissions could not be configured. This launcher version needs an update; do not retry an obsolete executable.";
            else
            {
                var failure=SshFailureSummary.Describe(ex);
                WizardFeedback.Text="First-time sign-in failed ("+failure.Code+"). "+failure.Guidance;
            }
            ServerLog.Text=WizardFeedback.Text;
        }
        finally
        {
            ServerLoginPassword.Clear();
            ServerSudoPassword.Clear();
            RefreshStagePackageReadiness();
        }
    }

    private void BrowseSshKey(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{Title="Select your PRIVATE SSH key file"};
        if (dialog.ShowDialog(this)==true) ServerKeyPath.Text=dialog.FileName;
    }

    private void SaveServer(object sender,RoutedEventArgs e)
    {
        try
        {
            var sameSession=
                string.Equals(_settings.ServerHost,ServerHost.Text.Trim(),StringComparison.OrdinalIgnoreCase)
                && _settings.ServerSshUser==ServerUser.Text.Trim()
                && _settings.ServerSshPort.ToString()==ServerPort.Text.Trim()
                && _settings.ServerPlatform==Platform(ServerPlatform)
                && _settings.ServerSshKeyPath==ServerKeyPath.Text.Trim()
                && _settings.ServerHostKeySha256==ServerFingerprint.Text.Trim();
            SaveSettings();
            if(!sameSession)
            {
                _serverSessionVerified=false;
                _serverInspected=false;
                _serverInventory=null;
                _serverSetupReviewed=false;
                _stagingReady=false;
                _stagingCheckCompleted=false;
                _serverScanError=null;
                SetWizardStep(0);
            }
            if (!sameSession) InvalidateServiceObservation();
            RefreshSetupGuide();
            RefreshStagePackageReadiness();
            RefreshServiceActionReadiness();
            ServerLog.Text=sameSession
                ? "Details saved; your authenticated SSH session remains valid."
                : "Server identity or SSH credentials changed; test the new connection before any operations.";
            Status("Local launcher preferences saved.");
        }
        catch(Exception ex) { Fail("Save preferences",ex); }
    }

    private async void TestRemote(object sender,RoutedEventArgs e)
    {
        // Only the newest check of the unchanged local identity can establish
        // SSH session readiness. No response contents are stored in the epoch.
        var attempt=++_serverVerificationEpoch;
        _serverSessionVerified=false; // Previous proof cannot authorize requests during re-verification.
        ClearSetupEvidenceForNewVerification();
        InvalidateServiceObservation();
        RefreshPlayerFormReadiness();
        RefreshStagePackageReadiness();
        try
        {
            var profile=ReadRemoteProfile();
            var platform=Platform(ServerPlatform);
            ServerLog.Text="Connecting to pinned SSH host…";
            var result=await _remote.CommandAsync(profile,
                platform=="Linux"?"uname -s":"cmd.exe /c ver",
                CancellationToken.None);
            if(attempt!=_serverVerificationEpoch)
            {
                ServerLog.Text="An older SSH result was ignored after connection settings changed or another check started. Verify SSH again.";
                return;
            }
            ServerLog.Text="Authenticated remote server responded: "+result;
            _serverSessionVerified=true;
            SaveSettings();
            SetWizardStep(3);
            RefreshStagePackageReadiness();
            RefreshServiceActionReadiness();
            WizardFeedback.Text="SSH connected. Inspecting existing server components.";
            RefreshSetupGuide();
            await InspectExistingServerAsync();
        }
        catch(Exception ex)
        {
            if(attempt!=_serverVerificationEpoch)return; // Ignore stale failures too.
            _serverSessionVerified=false;
            InvalidateServiceObservation();
            RefreshStagePackageReadiness();
            var failure=SshFailureSummary.Describe(ex);
            WizardFeedback.Text="SSH connection failed ("+failure.Code+"). "+failure.Guidance;
            ServerLog.Text=WizardFeedback.Text;
        }
    }

    private async void UploadServerPackage(object sender,RoutedEventArgs e)
    {
        if (_stagePackageBusy || _historicalMetadataBusy) return;
        if(_componentDownloadBusy||_launcherUpdateBusy)
        {
            Status("Finish the current launcher update or component download before private staging.");
            return;
        }
        var decision=CurrentStageDecision();
        RefreshStagePackageReadiness();
        if (!decision.CanStage || _stagedFile is null ||
            _stagedAsset?.Sha256 is null)
        {
            ServerLog.Text=decision.Heading+". "+decision.NextAction;
            return;
        }
        // No remote call before explicit, per-package player confirmation.
        if (ConfirmApproval(
            "Verified downloaded package: "+_stagedAsset.Name+"\n"
            +"Target platform: "+Platform(ServerPlatform)+"\n"
            +"Remote staging folder: "+ServerStaging.Text.Trim()+"\n\n"
            +"Upload this package via pinned-key SFTP into the private staging "
            +"folder only? The server package will be rehashed after transfer. "
            +"No running files, services or databases will be replaced.",
            "Confirm private server package staging",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes)
            return;

        // Recheck identity, transfer ownership and package choice after confirmation.
        if(ComponentTransferBusy||_launcherUpdateBusy)
        {
            Status("Private staging paused: another transfer is in progress.");
            return;
        }
        decision=CurrentStageDecision();
        if (!decision.CanStage || _stagedFile is null ||
            _stagedAsset?.Sha256 is null)
        {
            ServerLog.Text="Staging cancelled safely: "+decision.NextAction;
            RefreshStagePackageReadiness();
            return;
        }
        _stagePackageBusy=true;
        RefreshTransferControls();
        try
        {
            ServerLog.Text="Uploading approved verified component to private staging only…";
            var result=await _remote.StageVerifiedPackageAsync(ReadRemoteProfile(),
                _stagedFile,_stagedAsset.Sha256,CancellationToken.None);
            ServerLog.Text="Private server staging completed. No server installation performed. "
                +result;
        }
        catch(Exception ex)
        {
            // No exception text containing host, account, key paths or remote
            // operation details may be shown in the player-facing UI.
            var failure=SshFailureSummary.Describe(ex);
            ServerLog.Text="Private staging refused ("+failure.Code+"). "
                +failure.Guidance+" No live server files were installed.";
        }
        finally
        {
            _stagePackageBusy=false;
            RefreshTransferControls();
        }
    }

    private string SelectedService() =>
        (ServerService.SelectedItem as ComboBoxItem)?.Content?.ToString()??"";

    private void InvalidateServiceObservation()
    {
        ++_serviceSelectionEpoch;
        _serviceObservation=null;
        RefreshServiceActionReadiness();
    }

    private void ServiceSelectionChanged(object sender,SelectionChangedEventArgs e)
        => InvalidateServiceObservation();

    private void ServiceScopeChanged(object sender,RoutedEventArgs e)
        => InvalidateServiceObservation();

    private void ServicePasswordChanged(object sender,RoutedEventArgs e)
        => ++_servicePasswordEpoch;

    // Revision-only ownership: no identity strings or credentials retained.
    private readonly record struct ServiceRequestContext(long ServerEpoch,
        long SelectionEpoch,long PasswordEpoch);

    private ServiceRequestContext CaptureServiceRequestContext() =>
        new(_serverVerificationEpoch,_serviceSelectionEpoch,_servicePasswordEpoch);

    private bool ServiceRequestContextCurrent(ServiceRequestContext request) =>
        request==CaptureServiceRequestContext() && CurrentServerMatchesVerifiedSession();

    private bool OwnsServiceResponse(ServiceRequestContext request)
    {
        if(ServiceRequestContextCurrent(request))return true;
        WizardFeedback.Text="A previous service request finished after the server or service fields changed. Its response was discarded. Verify the original target before retrying.";
        return false;
    }

    private void AcceptServiceStatus(ServiceRequestContext request,string name,
        string platform,bool systemScope,string result)
    {
        if(!OwnsServiceResponse(request))return;
        var state=ServerServiceActionPolicy.ReadServiceState(result,platform);
        if(state is null)
        {
            _serviceObservation=null;
            WizardFeedback.Text="The service returned an unrecognized or missing installed-service state. No change controls are available.";
        }
        else
        {
            _serviceObservation=new ServiceObservation(name,platform,systemScope,state,
                DateTimeOffset.UtcNow);
            _serviceObservationServerEpoch=request.ServerEpoch;
            WizardFeedback.Text=name+" reported "+state+
                ". You can review the enabled next action above.";
        }
        RefreshServiceActionReadiness();
    }

    // Only the request that still owns the original password field may clear it.
    private void ClearServicePasswordIfOwned(ServiceRequestContext request)
    {
        if(ServiceRequestContextCurrent(request))ServerSudoPassword.Clear();
    }

    internal bool VerifySyntheticServiceContextOwnershipForQa()
    {
        if(Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true"
            ||Environment.GetEnvironmentVariable("RUNNER_TEMP") is null)
            throw new InvalidOperationException("R226 hosted WPF only.");
        var log=WizardFeedback.Text;
        SetSyntheticServerStageForQa(true,true);
        ServerService.SelectedIndex=0;
        UseSystemSudo.IsChecked=false;
        InvalidateServiceObservation();
        var original=CaptureServiceRequestContext();
        const string running="LoadState=loaded\nActiveState=active";
        AcceptServiceStatus(original,"worldserver","Linux",false,running);
        var passed=ServiceRequestContextCurrent(original)&&ServiceRestartButton.IsEnabled;
        ServerService.SelectedIndex=1;
        ServerService.SelectedIndex=0;
        AcceptServiceStatus(original,"worldserver","Linux",false,running);
        passed=passed&&!ServiceRequestContextCurrent(original)
            &&!ServiceRestartButton.IsEnabled&&ServiceStatusButton.IsEnabled;
        var scope=CaptureServiceRequestContext();
        UseSystemSudo.IsChecked=true;
        UseSystemSudo.IsChecked=false;
        passed=passed&&!ServiceRequestContextCurrent(scope);
        var host=CaptureServiceRequestContext();
        ServerHost.Text="different.example.invalid";
        SetSyntheticServerStageForQa(true,true);
        AcceptServiceStatus(host,"worldserver","Linux",false,running);
        passed=passed&&!ServiceRequestContextCurrent(host)&&!ServiceRestartButton.IsEnabled;
        var current=CaptureServiceRequestContext();
        AcceptServiceStatus(current,"worldserver","Linux",false,running);
        passed=passed&&ServiceRestartButton.IsEnabled;
        // A new proof, even for the same endpoint, needs fresh status.
        ++_serverVerificationEpoch;
        RefreshServiceActionReadiness();
        passed=passed&&!ServiceRequestContextCurrent(current)&&!ServiceRestartButton.IsEnabled
            &&ServiceStatusButton.IsEnabled;
        var renewed=CaptureServiceRequestContext();
        AcceptServiceStatus(renewed,"worldserver","Linux",false,running);
        passed=passed&&ServiceRestartButton.IsEnabled;
        ServerSudoPassword.Password="SyntheticOld123";
        var password=CaptureServiceRequestContext();
        ServerSudoPassword.Password="SyntheticNew123";
        ClearServicePasswordIfOwned(password);
        passed=passed&&!OwnsServiceResponse(password)
            &&ServerSudoPassword.Password=="SyntheticNew123";
        ClearServicePasswordIfOwned(CaptureServiceRequestContext());
        passed=passed&&ServerSudoPassword.Password.Length==0;
        // Exercise the actual WPF control guard with no remote operations.
        var previousBoundary=_provisionedServiceBoundary;
        try
        {
            _provisionedServiceBoundary=new();
            var fingerprint=ServerFingerprint.Text.Trim();
            _provisionedServiceBoundary.Begin(fingerprint);
            InvalidateServiceObservation();
            AcceptServiceStatus(CaptureServiceRequestContext(),"worldserver","Linux",false,running);
            passed=passed&&!ServiceStatusButton.IsEnabled&&!ServiceStartButton.IsEnabled
                &&!ServiceStopButton.IsEnabled&&!ServiceRestartButton.IsEnabled;
            _provisionedServiceBoundary.RecordReceipt(fingerprint,"wowrs_0000000000000000");
            ++_serverVerificationEpoch;
            RefreshServiceActionReadiness();
            passed=passed&&!ServiceStatusButton.IsEnabled&&!ServiceRestartButton.IsEnabled
                &&ServiceActionReadinessText.Text.Contains("wowrs_0000000000000000",StringComparison.Ordinal)
                &&InstanceReadinessButton.Visibility==Visibility.Visible
                &&InstanceReadinessReportText.Text.Contains("wowrs_0000000000000000",StringComparison.Ordinal)
                &&InstanceReadinessReportText.Text.Contains("Database migrations: not verified",StringComparison.Ordinal)
                &&InstanceReadinessReportText.Text.Contains("No server request sent",StringComparison.Ordinal);
            // Exercise the real panel transition and Back route without a remote request.
            var priorAdvanced=_advancedServerOpen;
            if(!priorAdvanced)ToggleServerAdvanced(this,new RoutedEventArgs());
            OpenInstanceReadiness(this,new RoutedEventArgs());
            passed=passed&&InstanceReadinessPanel.Visibility==Visibility.Visible
                &&ServerAdvancedExpander.Visibility==Visibility.Collapsed
                &&InstanceReadinessRefreshButton.IsEnabled;
            ToggleServerAdvanced(this,new RoutedEventArgs());
            passed=passed&&_advancedServerOpen
                &&InstanceReadinessPanel.Visibility==Visibility.Collapsed
                &&ServerAdvancedExpander.Visibility==Visibility.Visible;
            if(!priorAdvanced)ToggleServerAdvanced(this,new RoutedEventArgs());
            var priorVerified=_serverSessionVerified;
            _serverSessionVerified=false;
            RefreshInstanceReadinessView();
            passed=passed&&InstanceReadinessButton.Visibility==Visibility.Collapsed
                &&!InstanceReadinessReportText.Text.Contains("wowrs_",StringComparison.Ordinal);
            _serverSessionVerified=priorVerified;
            RefreshInstanceReadinessView();
        }
        finally
        {
            _provisionedServiceBoundary=previousBoundary;
            InvalidateServiceObservation();
            WizardFeedback.Text=log;
        }
        return passed;
    }

    private ServiceActionReadiness CurrentServiceActionReadiness() =>
        ManagementLifecycleBlocked||_playerActionBusy
            ?new(false,false,false,false,"Server request paused",
                "Finish the current launcher update, streaming host action or player request first.")
            :_provisionedServiceBoundary.Review(ServerFingerprint.Text.Trim(),Platform(ServerPlatform),
                ServerServiceActionPolicy.Review(_serverSessionVerified,
                CurrentServerMatchesVerifiedSession(),_serviceActionBusy,
                SelectedService(),Platform(ServerPlatform),UseSystemSudo.IsChecked==true,
                _serviceObservationServerEpoch==_serverVerificationEpoch
                    ?_serviceObservation:null));

    private void RefreshServiceActionReadiness()
    {
        // WPF can raise XAML events during InitializeComponent.
        if(ServiceActionReadinessText is null || ServiceStatusButton is null
            || ServiceStartButton is null || ServiceStopButton is null
            || ServiceRestartButton is null || ServerService is null
            || ServerPlatform is null || UseSystemSudo is null
            || ServerHost is null || ServerUser is null || ServerPort is null
            || ServerFingerprint is null || ServerKeyPath is null)
            return;
        var review=CurrentServiceActionReadiness();
        ServiceActionReadinessText.Text=review.Heading+". "+review.Guidance;
        ServiceStatusButton.IsEnabled=review.CanCheck;
        ServiceStartButton.IsEnabled=review.CanStart;
        ServiceStopButton.IsEnabled=review.CanStop;
        ServiceRestartButton.IsEnabled=review.CanRestart;
        RefreshInstanceReadinessView();
        RefreshServerStepFocusCue();
    }

    private async void ServerStatus(object sender,RoutedEventArgs e)
        => await ManageServiceAsync("status");
    private async void ServerStart(object sender,RoutedEventArgs e)
        => await ManageServiceAsync("start");
    private async void ServerStop(object sender,RoutedEventArgs e)
        => await ManageServiceAsync("stop");
    private async void ServerRestart(object sender,RoutedEventArgs e)
        => await ManageServiceAsync("restart");

    private async Task ManageServiceAsync(string action)
    {
        var review=CurrentServiceActionReadiness();
        var permitted=action switch
        {
            "status"=>review.CanCheck,
            "start"=>review.CanStart,
            "stop"=>review.CanStop,
            "restart"=>review.CanRestart,
            _=>false
        };
        if(!permitted)
        {
            WizardFeedback.Text=review.Heading+". "+review.Guidance;
            RefreshServiceActionReadiness();
            return;
        }

        // Capture the exact service and scope being approved.
        var name=SelectedService();
        var platform=Platform(ServerPlatform);
        var systemScope=UseSystemSudo.IsChecked==true;
        var request=CaptureServiceRequestContext();
        if(action!="status" && ConfirmApproval(
            "Request "+action.ToUpperInvariant()+" for legacy service wowrs-"+name+
            " ("+(systemScope?"system":platform=="Linux"?"user":"Windows")+
            " scope) on the currently verified "+platform+" SSH server?\n"+
            "This is not a newly provisioned instance-specific service.\n"+
            "Your previous read-only status check indicated "+
            (_serviceObservation?.State??"unknown")+".\n"+
            "No database changes are requested. Select Status again "+
            "afterwards to confirm the service's real state.",
            "Confirm private server service operation",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes)
            return;
        // A modal dialog can change focus/settings, never bypass the guard.
        review=CurrentServiceActionReadiness();
        permitted=action switch
        {
            "status"=>review.CanCheck,
            "start"=>review.CanStart,
            "stop"=>review.CanStop,
            "restart"=>review.CanRestart,
            _=>false
        };
        if(!permitted || !ServiceRequestContextCurrent(request) || SelectedService()!=name
            || Platform(ServerPlatform)!=platform
            || (UseSystemSudo.IsChecked==true)!=systemScope)
        {
            WizardFeedback.Text="Service selection or identity changed. "+
                "Check Status again; no remote command started.";
            InvalidateServiceObservation();
            return;
        }

        _serviceActionBusy=true;
        _serviceObservation=null; // Never reuse state after an operation starts.
        RefreshManagementLifecycleControls();
        try
        {
            var profile=ReadRemoteProfile();
            var result=systemScope
                ?await _remote.ManageSystemServiceAsync(profile,name,action,
                    ServerSudoPassword.Password,CancellationToken.None)
                :(action=="status"
                    ?await _remote.StatusAsync(profile,name,CancellationToken.None)
                    :await _remote.ManageAsync(profile,name,action,CancellationToken.None));
            if(!OwnsServiceResponse(request))return;
            if(action=="status")
                AcceptServiceStatus(request,name,platform,systemScope,result);
            else
            {
                WizardFeedback.Text=name+" "+action+" request returned. "+
                    "Its resulting state is NOT verified. Select Check status again.";
            }
        }
        catch(Exception ex)
        {
            if(OwnsServiceResponse(request))
            {
                _serviceObservation=null;
                var failure=SshFailureSummary.Describe(ex);
                WizardFeedback.Text="Service request refused ("+failure.Code+"). "+
                    failure.Guidance+" No resulting service state is assumed.";
            }
        }
        finally
        {
            ClearServicePasswordIfOwned(request);
            _serviceActionBusy=false;
            RefreshManagementLifecycleControls();
        }
    }

    private void BrowseLocalServer(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select your local server files/configs folder"};
        if (dialog.ShowDialog(this)==true)
        {
            LocalServerPath.Text=dialog.FolderName;
            SaveSettings();
            RefreshSetupGuide();
        }
    }
    private void BrowseBackupFolder(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select a private server backup destination"};
        if (dialog.ShowDialog(this)==true)
        {
            BackupFolder.Text=dialog.FolderName;
            SaveSettings();
        }
    }
    private void BrowseBackupArchive(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFileDialog{
            Title="Select a launcher-created verified server backup",
            Filter="Server backup ZIP (*.zip)|*.zip"};
        if (dialog.ShowDialog(this)==true) BackupArchive.Text=dialog.FileName;
    }
    private void BrowseRestoreDestination(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Choose parent folder for a NEW restore folder"};
        if (dialog.ShowDialog(this)==true)
            RestoreDestination.Text=Path.Combine(dialog.FolderName,
                "wowrs-restore-"+DateTime.UtcNow.ToString("yyyyMMddTHHmmss"));
    }

    // Read-only checks; never enumerate large client folders or access DELL.
    private string?[] ProtectedClientBackupPaths() => new string?[]
    {
        _settings.OriginalRetailRoot,OriginalPath.Text,
        _settings.CopiesDirectory,CopyDestination.Text,
        _settings.SelectedClientCopy,_selectedCopy?.CopyRoot
    };

    private void BackupPathsChanged(object sender,TextChangedEventArgs e)
    {
        // WPF can fire TextChanged during InitializeComponent.
        if (BackupReadinessText is not null && RestoreReadinessText is not null)
            RefreshBackupGuidance();
    }

    private void RefreshBackupGuidance()
    {
        if (BackupReadinessText is null || RestoreReadinessText is null)
            return;
        var protectedRoots=ProtectedClientBackupPaths();
        var backup=ServerBackupPreflight.Backup(
            LocalServerPath.Text,BackupFolder.Text,protectedRoots);
        var restore=ServerBackupPreflight.Restore(
            BackupArchive.Text,RestoreDestination.Text,
            LocalServerPath.Text,BackupFolder.Text,protectedRoots);
        BackupReadinessText.Text=(backup.Ready?"Ready: ":"Before backing up: ")+backup.Explanation;
        RestoreReadinessText.Text=(restore.Ready?"Ready: ":"Before restoring: ")+restore.Explanation;
        CreateServerBackupButton.IsEnabled=backup.Ready;
        RestoreServerBackupButton.IsEnabled=restore.Ready;
    }

    private async void CreateServerBackup(object sender,RoutedEventArgs e)
    {
        var preflight=ServerBackupPreflight.Backup(LocalServerPath.Text,
            BackupFolder.Text,ProtectedClientBackupPaths());
        RefreshBackupGuidance();
        if (!preflight.Ready)
        {
            BackupLog.Text=preflight.Explanation;
            return;
        }
        if (ConfirmApproval(
            "Create a private backup of the selected server FILES and configurations?\n"
            +"SQL databases are NOT included; use a separate database backup. "
            +"Configuration files may contain secrets; keep the backup private.",
            "Confirm server-file backup",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        try
        {
            BackupLog.Text="Archiving original server files (not modifying server)…";
            var progress=new Progress<string>(message=>BackupLog.Text=message);
            var path=await _backups.BackupAsync(LocalServerPath.Text,BackupFolder.Text,
                progress,CancellationToken.None);
            BackupArchive.Text=path;
            BackupLog.Text="Private backup verified and saved: "+path;
        }
        catch(Exception ex) { Fail("Server backup refused",ex); }
    }

    private async void RestoreServerBackup(object sender,RoutedEventArgs e)
    {
        var preflight=ServerBackupPreflight.Restore(BackupArchive.Text,
            RestoreDestination.Text,LocalServerPath.Text,BackupFolder.Text,
            ProtectedClientBackupPaths());
        RefreshBackupGuidance();
        if (!preflight.Ready)
        {
            BackupLog.Text=preflight.Explanation;
            return;
        }
        if (ConfirmApproval(
            "Verify backup checksum, every ZIP entry and restore into a NEW EMPTY folder?\n"
            +"No running files, original data or existing database will be overwritten.",
            "Confirm isolated server restore",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
        try
        {
            var progress=new Progress<string>(message=>BackupLog.Text=message);
            var path=await _backups.RestoreToNewFolderAsync(
                BackupArchive.Text,RestoreDestination.Text,progress,CancellationToken.None);
            BackupLog.Text=path;
        }
        catch(Exception ex) { Fail("Server restore refused",ex); }
    }

    private async void BackupRemoteDatabases(object sender,RoutedEventArgs e)
    {
        if (ConfirmApproval(
            "Back up the four TrinityCore MySQL schemas (auth, characters, world, hotfixes) "
            +"on the configured Linux server?\n\n"
            +"The host must have mysqldump and an owner-created, restricted "
            +"~/.wowrs/mysql-backup.cnf. Credentials are NEVER copied to the launcher. "
            +"This creates a NEW backup on the server and never restores databases.",
            "Confirm four-database backup",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
        try
        {
            BackupLog.Text="Creating a consistent four-schema backup remotely…";
            var reply=await _remote.BackupLinuxDatabasesAsync(
                ReadRemoteProfile(),CancellationToken.None);
            BackupLog.Text="Server-side SQL backup created:\n"+reply;
        }
        catch(Exception ex) { Fail("Remote database backup refused",ex); }
    }

    private RemoteProfile? AccountConnection() =>
        UseRemoteAccounts.IsChecked==true?ReadRemoteProfile():null;

    // All SOAP actions share a single busy gate. A held controller A or
    // repeated touch tap cannot overlap account creates/password resets.
    // No action is started by merely opening the Players workspace.
    private bool BeginPlayerAction(bool requiresPlayer)
    {
        if(_playerActionBusy || !PlayerTransportVerifiedForAction()
            || ManagementLifecycleBlocked || _serviceActionBusy)
        {
            RefreshPlayerFormReadiness();
            return false;
        }
        var state=CurrentPlayerFormReview();
        if(!(requiresPlayer?state.CanMutate:state.CanList))
        {
            AccountsLog.Text=requiresPlayer
                ? "Complete the administrator and player fields before this action."
                : "Enter restricted SOAP administrator credentials before listing accounts.";
            RefreshPlayerFormReadiness();
            return false;
        }
        _playerActionBusy=true;
        RefreshManagementLifecycleControls();
        return true;
    }

    private void FinishPlayerAction()
    {
        _playerActionBusy=false;
        RefreshManagementLifecycleControls();
    }

    private async void CreateAccount(object sender,RoutedEventArgs e)
    {
        if(_playerActionBusy || !PlayerTransportVerifiedForAction()
            || !CurrentPlayerFormReview().CanMutate)
        {
            RefreshPlayerFormReadiness();
            return;
        }
        var approved=CapturePlayerRequestContext();
        if (ConfirmApproval(
            "Create player "+PlayerUsername.Text+" using your restricted SOAP administrator?\n"
            +"The player password is sent only to server loopback (or inside verified SSH), "
            +"and is never written to disk.",
            "Create player account",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        if(!RecheckPlayerApproval(approved))return;
        if(!BeginPlayerAction(requiresPlayer:true))return;
        try
        {
            AccountsLog.Text="Sending one authorized player creation request.";
            var result=await _accounts.CreateAsync(PlayerUsername.Text,PlayerPassword.Password,
                SoapUsername.Text,SoapPassword.Password,AccountConnection(),CancellationToken.None);
            if(OwnsPlayerResponse(approved))
            {
                AccountsLog.Text=result;
                PlayerPassword.Clear();
            }
        }
        catch(Exception ex)
        {
            if(OwnsPlayerResponse(approved))Fail("Account creation refused",ex);
        }
        finally { FinishPlayerAction(); }
    }

    private async void ResetAccount(object sender,RoutedEventArgs e)
    {
        if(_playerActionBusy || !PlayerTransportVerifiedForAction()
            || !CurrentPlayerFormReview().CanMutate)
        {
            RefreshPlayerFormReadiness();
            return;
        }
        var approved=CapturePlayerRequestContext();
        if (ConfirmApproval(
            "Reset password for player "+PlayerUsername.Text+"?\n"
            +"This action changes that player's server account and cannot be undone without another reset.",
            "Confirm player password reset",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
        if(!RecheckPlayerApproval(approved))return;
        if(!BeginPlayerAction(requiresPlayer:true))return;
        try
        {
            AccountsLog.Text="Sending one approved player password reset.";
            var result=await _accounts.ResetPasswordAsync(PlayerUsername.Text,PlayerPassword.Password,
                SoapUsername.Text,SoapPassword.Password,AccountConnection(),CancellationToken.None);
            if(OwnsPlayerResponse(approved))
            {
                AccountsLog.Text=result;
                PlayerPassword.Clear();
            }
        }
        catch(Exception ex)
        {
            if(OwnsPlayerResponse(approved))Fail("Password reset refused",ex);
        }
        finally { FinishPlayerAction(); }
    }

    private async void ListAccounts(object sender,RoutedEventArgs e)
    {
        var request=CapturePlayerRequestContext();
        if(!BeginPlayerAction(requiresPlayer:false))return;
        try
        {
            AccountsLog.Text="Querying restricted owner SOAP account service.";
            var result=await _accounts.ListAsync(SoapUsername.Text,SoapPassword.Password,
                AccountConnection(),CancellationToken.None);
            if(OwnsPlayerResponse(request))AccountsLog.Text=result;
        }
        catch(Exception ex)
        {
            if(OwnsPlayerResponse(request))Fail("Account listing refused",ex);
        }
        finally { FinishPlayerAction(); }
    }
    private void OpenRepository(object sender,RoutedEventArgs e) =>
        OpenUrl("https://github.com/WillDeVos/wow-retail-singleplayer");

    private void OpenBuildInstructions(object sender,RoutedEventArgs e) =>
        OpenUrl("https://github.com/WillDeVos/wow-retail-singleplayer/tree/main/native-launcher");
}
