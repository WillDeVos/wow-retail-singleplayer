using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using WoWRetailLauncher.Models;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow : Window
{
    private readonly ClientManager _client = new();
    private readonly LegacySnapshotManager _legacy = new();
    private readonly ReleaseClient _releasesClient = new();
    private readonly RemoteServer _remote = new();
    private readonly ServerBackups _backups = new();
    private readonly PlayerAccounts _accounts = new();
    private readonly LauncherSettings _settings = LocalSettings.Load();
    private ClientInspection? _inspection;
    private CancellationTokenSource? _copyCancellation;
    private CancellationTokenSource? _legacyCancellation;
    private IReadOnlyList<ProjectRelease> _releases = Array.Empty<ProjectRelease>();
    private string? _stagedFile;
    private ReleaseAsset? _stagedAsset;
    private ClientCopyReceipt? _selectedCopy;

    public MainWindow()
    {
        InitializeComponent();
        OriginalPath.Text = _settings.OriginalRetailRoot;
        CopyDestination.Text = _settings.CopiesDirectory;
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
        LocalServerPath.Text = Path.Combine(LocalSettings.Home, "servers");
        BackupFolder.Text = Path.Combine(LocalSettings.Home, "backups");
        Loaded += async (_,_) => await FirstLaunchAsync();
        Closing += (_,e) =>
        {
            if (_copyCancellation!=null)
            {
                if (MessageBox.Show(this,
                    "A client copy is in progress. Stop and keep its resumable files?",
                    "Preserve your progress", MessageBoxButton.YesNo, MessageBoxImage.Question)
                    != MessageBoxResult.Yes)
                {
                    e.Cancel = true; return;
                }
                _copyCancellation.Cancel();
            }
            _legacyCancellation?.Cancel();
            SaveSettings();
        };
    }

    private static string GiB(long bytes) => $"{bytes/(1024.0*1024*1024):N1} GiB";
    private void Status(string line) { FooterStatus.Text=line; }
    private static string Platform(ComboBox box) =>
        (box.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Windows";
    private void Fail(string title,Exception ex)
    {
        Status(title+": "+ex.Message);
        MessageBox.Show(this,ex.Message,title,MessageBoxButton.OK,MessageBoxImage.Warning);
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
        LocalSettings.Save(_settings);
    }

    private async Task FirstLaunchAsync()
    {
        RefreshCopiesInternal();
        if (_selectedCopy==null)
        {
            MainTabs.SelectedItem=ClientTab;
            Status("First launch — find your existing retail client, then choose a copy destination.");
        }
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
        await RefreshReleaseListAsync(false);
    }

    private async Task InspectAsync()
    {
        var path=OriginalPath.Text.Trim();
        if (path.Length==0)
            throw new InvalidOperationException("Browse to your original World of Warcraft retail game folder.");
        ClientInspectionLabel.Text="Inspecting retail version, directories and size…";
        _inspection=await Task.Run(()=>_client.InspectOriginal(path));
        ClientInspectionLabel.Text=$"Retail {_inspection.Version} · {_inspection.FileCount:N0} files · {GiB(_inspection.TotalBytes)}";
        var offers=await Task.Run(()=>_client.SuggestDestinations(_inspection));
        DestinationList.ItemsSource=offers.Select(o=>new StorageChoice(o)).ToArray();
        if (string.IsNullOrWhiteSpace(CopyDestination.Text))
        {
            var best=offers.FirstOrDefault(x=>x.EnoughSpace);
            if (best!=null) CopyDestination.Text=best.Folder;
        }
        CheckSpaceInternal();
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
            CreateCopyButton.IsEnabled=check.EnoughSpace && _copyCancellation==null;
        }
        catch(Exception ex)
        {
            DiskInfo.Text="Destination refused: "+ex.Message;
            CreateCopyButton.IsEnabled=false;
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

    private void RefreshCopiesInternal()
    {
        var entries=string.IsNullOrWhiteSpace(CopyDestination.Text)
            ? Array.Empty<ClientCopyReceipt>()
            : _client.ListCopies(CopyDestination.Text);
        SavedCopiesList.ItemsSource=entries.Select(x=>new CopyChoice(x)).ToArray();
        var last=entries.FirstOrDefault(x=>x.FullSha256Verified
            && string.Equals(x.CopyRoot,_settings.SelectedClientCopy,StringComparison.OrdinalIgnoreCase));
        if (last!=null)
        {
            _selectedCopy=last;
            OverviewClient.Text=last.Version+" (verified copy)";
        }
    }
    private void RefreshCopies(object sender,RoutedEventArgs e) => RefreshCopiesInternal();

    private void CancelLegacySnapshot(object sender, RoutedEventArgs e)
        => _legacyCancellation?.Cancel();

    private async void BrowseLegacySnapshot(object sender, RoutedEventArgs e)
    {
        if (_legacyCancellation != null) return;
        var picker = new OpenFolderDialog {
            Title = "Select the existing R51 ClientSnapshots/retail-VERSION-DATE archive"
        };
        if (picker.ShowDialog(this) != true) return;
        _legacyCancellation = new CancellationTokenSource();
        BrowseLegacySnapshotButton.IsEnabled = false;
        LegacyArchiveStatus.Text = "Checking the private R51 receipt and archive, read-only...";
        try
        {
            var progress = new Progress<CopyProgress>(p =>
                LegacyArchiveStatus.Text = $"Read-only {p.Percent:N1}% · {p.VerifiedFiles:N0}/{p.TotalFiles:N0} files · {p.CurrentFile}");
            var result = await Task.Run(() => _legacy.VerifyReadOnly(
                picker.FolderName, progress, _legacyCancellation.Token));
            LegacyArchiveStatus.Text = result.FullyReverified
                ? $"R51 archive independently verified: {result.Version} · {result.Files:N0} files · {GiB(result.Bytes)}. "
                  + "No files written; archive remains separate from playable copies."
                : $"R51 archive NOT verified ({result.Phase}). Do not launch or duplicate until the original R51 job is sealed.";
            Status(result.Message);
        }
        catch (OperationCanceledException)
        {
            LegacyArchiveStatus.Text = "Read-only archive check cancelled. No snapshot files changed.";
        }
        catch (Exception ex) { Fail("R51 archive remains unaccepted", ex); }
        finally
        {
            _legacyCancellation.Dispose();
            _legacyCancellation = null;
            BrowseLegacySnapshotButton.IsEnabled = true;
        }
    }


    private void SelectCopy(object sender,RoutedEventArgs e)
    {
        if (SavedCopiesList.SelectedItem is not CopyChoice choice)
        {
            MessageBox.Show(this,"Select a saved client copy from the list."); return;
        }
        var actual=_client.ReadReceipt(choice.Receipt.CopyRoot);
        if (actual is null || !actual.FullSha256Verified)
        {
            MessageBox.Show(this,"This copy is incomplete or its receipt cannot be validated. Resume first.");
            return;
        }
        _selectedCopy=actual;
        _settings.SelectedClientCopy=actual.CopyRoot;
        SaveSettings();
        OverviewClient.Text=actual.Version+" (verified copy)";
        ClientStatus.Text="Selected "+actual.Version+" · "+actual.CopyRoot;
        CheckCompatibility(null!,null!);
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
                if (MessageBox.Show(this,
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
            _selectedCopy=result;
            _settings.SelectedClientCopy=result.CopyRoot;
            SaveSettings();
            RefreshCopiesInternal();
            OverviewClient.Text=result.Version+" (verified)";
            Status("Full independent client copy verified: "+result.Version);
            ClientStatus.Text="Saved and SHA-256 verified "+result.TotalFiles+" files at "+target
                +". Compatible server still required for gameplay.";
            MessageBox.Show(this,"Your independent retail client copy passed all file SHA-256 checks.\n"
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
            ResumeCopyButton.IsEnabled=true;
            CheckSpaceInternal();
        }
    }

    private void OpenClient(object sender,RoutedEventArgs e) => MainTabs.SelectedItem=ClientTab;
    private void OpenReleases(object sender,RoutedEventArgs e) => MainTabs.SelectedItem=ReleasesTab;
    private void OpenServer(object sender,RoutedEventArgs e) => MainTabs.SelectedItem=ServersTab;
    private void TabsChanged(object sender,SelectionChangedEventArgs e)
    {
        if (e.Source!=MainTabs) return;
        if (MainTabs.SelectedItem==ClientTab) RefreshCopiesInternal();
    }

    private async void RefreshReleases(object sender,RoutedEventArgs e)
        => await RefreshReleaseListAsync(true);

    private async Task RefreshReleaseListAsync(bool showError)
    {
        ReleasesStatus.Text="Checking official GitHub releases…";
        try
        {
            var releases=await _releasesClient.GetReleasesAsync(CancellationToken.None);
            _releases=releases;
            ReleaseSelector.ItemsSource=releases;
            if (releases.Count>0) ReleaseSelector.SelectedIndex=0;
            ReleasesStatus.Text=$"{releases.Count} public release(s); assets are checked before staging.";
            OverviewRelease.Text=releases.Count>0?releases[0].Tag:"No releases available";
            FilterReleaseAssets();
        }
        catch(Exception ex)
        {
            ReleasesStatus.Text="GitHub release check: "+ex.Message;
            if (showError) Fail("GitHub release check",ex);
        }
    }

    private void FilterReleases(object sender,SelectionChangedEventArgs e)
        => FilterReleaseAssets();

    private void FilterReleaseAssets()
    {
        if (AssetsList==null || ReleaseSelector==null || DownloadPlatform==null) return;
        var release=ReleaseSelector.SelectedItem as ProjectRelease;
        var platform=Platform(DownloadPlatform);
        AssetsList.ItemsSource=release?.Assets.Where(a=>platform=="All"
            || a.Platform==platform || a.Platform=="Universal").ToArray()
            ?? Array.Empty<ReleaseAsset>();
    }

    private async void DownloadAsset(object sender,RoutedEventArgs e)
    {
        if (AssetsList.SelectedItem is not ReleaseAsset asset ||
            ReleaseSelector.SelectedItem is not ProjectRelease release)
        {
            MessageBox.Show(this,"Select a platform-specific GitHub release asset."); return;
        }
        try
        {
            DownloadsLog.Text="Downloading and checking SHA-256: "+asset.Name;
            var progress=new Progress<double>(p=>DownloadProgressBar.Value=p);
            _stagedFile=await _releasesClient.DownloadVerifiedAsync(asset,release.Tag,
                progress,CancellationToken.None);
            _stagedAsset=asset;
            DownloadsLog.Text="SHA-256 verified: "+_stagedFile+
                "\nStaged only. No live server files changed.";
            Status("Source-linked GitHub asset verified and staged.");
        }
        catch(Exception ex) { Fail("Release download refused",ex); }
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

    private void SelfUpdate(object sender,RoutedEventArgs e)
    {
        if (_stagedFile==null || _stagedAsset?.Sha256==null ||
            !_stagedAsset.Name.Contains("Native",StringComparison.OrdinalIgnoreCase) ||
            !_stagedAsset.Name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show(this,"First select and download a NEW native Windows launcher "
                +"release with a verified GitHub SHA-256 digest. The older Python preview is not an update.");
            return;
        }
        if (MessageBox.Show(this,
            "Replace this native portable launcher with the SHA-256 verified downloaded version?\n"
            +"A temporary copy of this same executable applies the update after exit. "
            +"The previous EXE is retained for rollback. No Scheduled Tasks or scripts are needed.",
            "Self-update native launcher",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        try { SelfUpdater.Begin(_stagedFile,_stagedAsset.Sha256); }
        catch(Exception ex) { Fail("Native self-update refused",ex); }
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
            ServerLog.Text="Server presented fingerprint: "+observed+"\n\n"
                +"IMPORTANT: Independently verify it with the server owner before typing it in "
                +"the Pinned fingerprint box. This preview alone does NOT prove the server identity. "
                +"On Linux, ask the server administrator to compare the correct host-key "
                +"public file with ssh-keygen -lf; the SSH key algorithm must match.";
        }
        catch(Exception ex) { Fail("Could not read remote host identity",ex); }
    }

    private async void BootstrapSshKey(object sender,RoutedEventArgs e)
    {
        try
        {
            var target=ReadRemoteProfile(requireKey:false);
            var oneTimePassword=ServerLoginPassword.Password;
            if (string.IsNullOrEmpty(oneTimePassword))
                throw new InvalidOperationException("Enter the SSH account password for initial setup.");
            if (File.Exists(target.KeyPath))
                throw new InvalidOperationException("A private key is already configured. Test it first, "
                    +"or clear the key path to create a fresh dedicated launcher key.");
            if (MessageBox.Show(this,
                "Before entering your password, you must have verified the host fingerprint "
                +"OUTSIDE this launcher (for example via the server console).\n\n"
                +"Server: "+target.Host+"\n"
                +"Expected SHA256 fingerprint: "+target.HostKeySha256+"\n\n"
                +"Did you independently confirm this fingerprint?",
                "Trust verified server and create SSH key",
                MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)
                return;
            ServerLog.Text="Connecting with one-time password, installing public key "
                +"and testing key-only login…";
            var generated=await _sshFirstRun.InstallKeyAsync(target,oneTimePassword,
                CancellationToken.None);
            ServerKeyPath.Text=generated;
            SaveSettings();
            ServerLog.Text="SSH key-based sign-in confirmed. New private key stored in "
                +"your protected local user folder. Future server operations use this key. "
                +"Your login password was NOT saved.";
            OverviewServer.Text=target.Host+" (key sign-in verified)";
        }
        catch(Exception ex) { Fail("SSH first-time setup refused",ex); }
        finally
        {
            ServerLoginPassword.Clear();
            ServerSudoPassword.Clear();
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
            SaveSettings();
            ServerLog.Text="Server details saved locally (SSH passwords/private-key contents were not saved).";
            Status("Local launcher preferences saved.");
        }
        catch(Exception ex) { Fail("Save preferences",ex); }
    }

    private async void TestRemote(object sender,RoutedEventArgs e)
    {
        try
        {
            ServerLog.Text="Connecting to pinned SSH host…";
            var result=await _remote.CommandAsync(ReadRemoteProfile(),
                Platform(ServerPlatform)=="Linux"?"uname -s":"cmd.exe /c ver",
                CancellationToken.None);
            ServerLog.Text="Authenticated remote server responded: "+result;
            OverviewServer.Text=ServerHost.Text.Trim()+" ("+Platform(ServerPlatform)+")";
        }
        catch(Exception ex) { Fail("SSH connection refused",ex); }
    }

    private async void UploadServerPackage(object sender,RoutedEventArgs e)
    {
        if (_stagedFile==null || _stagedAsset?.Sha256==null)
        {
            MessageBox.Show(this,"First download a SHA-256 verified server package in Releases."); return;
        }
        if (_stagedAsset.Component is not ("Server" or "Configuration" or "Database" or "Extractors"))
        {
            MessageBox.Show(this,"Only verified server/configuration/database/tool packages can be remotely staged."); return;
        }
        var remotePlatform=Platform(ServerPlatform);
        if (_stagedAsset.Platform is not "Universal" && _stagedAsset.Platform!=remotePlatform)
        {
            MessageBox.Show(this,"Package platform differs from the selected remote server. Nothing staged."); return;
        }
        if (MessageBox.Show(this,
            "Stage "+_stagedAsset.Name+" to the private remote SFTP directory?\n"
            +"No running files, databases or services will be replaced.",
            "Confirm non-destructive staging",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        try
        {
            var result=await _remote.StageVerifiedPackageAsync(ReadRemoteProfile(),
                _stagedFile,_stagedAsset.Sha256,CancellationToken.None);
            ServerLog.Text=result;
        }
        catch(Exception ex) { Fail("Remote staging refused",ex); }
    }

    private string SelectedService() =>
        (ServerService.SelectedItem as ComboBoxItem)?.Content?.ToString()??"worldserver";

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
        if (action!="status" && MessageBox.Show(this,
            $"{action.ToUpperInvariant()} the configured {SelectedService()} service on {ServerHost.Text.Trim()}?\n"
            +"The service must already be installed on the server. No database changes are made.",
            "Confirm remote service action",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
        try
        {
            ServerLog.Text="Remote "+action+"…";
            var profile=ReadRemoteProfile();
            var result=UseSystemSudo.IsChecked==true
                ?await _remote.ManageSystemServiceAsync(profile,SelectedService(),action,
                    ServerSudoPassword.Password,CancellationToken.None)
                :(action=="status"
                    ?await _remote.StatusAsync(profile,SelectedService(),CancellationToken.None)
                    :await _remote.ManageAsync(profile,SelectedService(),action,CancellationToken.None));
            ServerLog.Text="Remote "+SelectedService()+" "+action+": "+result;
            OverviewServer.Text=profile.Host+" (SSH verified)";
        }
        catch(Exception ex) { Fail("Remote service action refused",ex); }
        finally { ServerSudoPassword.Clear(); }
    }

    private void BrowseLocalServer(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select your local server files/configs folder"};
        if (dialog.ShowDialog(this)==true) LocalServerPath.Text=dialog.FolderName;
    }
    private void BrowseBackupFolder(object sender,RoutedEventArgs e)
    {
        var dialog=new OpenFolderDialog{Title="Select a private server backup destination"};
        if (dialog.ShowDialog(this)==true) BackupFolder.Text=dialog.FolderName;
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

    private async void CreateServerBackup(object sender,RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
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
        if (MessageBox.Show(this,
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
        if (MessageBox.Show(this,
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

    private async void CreateAccount(object sender,RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
            "Create player "+PlayerUsername.Text+" using your restricted SOAP administrator?\n"
            +"The player password is sent only to server loopback (or inside verified SSH), "
            +"and is never written to disk.",
            "Create player account",MessageBoxButton.YesNo,
            MessageBoxImage.Question)!=MessageBoxResult.Yes) return;
        try
        {
            var result=await _accounts.CreateAsync(PlayerUsername.Text,PlayerPassword.Password,
                SoapUsername.Text,SoapPassword.Password,AccountConnection(),CancellationToken.None);
            AccountsLog.Text=result;
            PlayerPassword.Clear();
        }
        catch(Exception ex) { Fail("Account creation refused",ex); }
    }

    private async void ResetAccount(object sender,RoutedEventArgs e)
    {
        if (MessageBox.Show(this,
            "Reset password for player "+PlayerUsername.Text+"?\n"
            +"This action changes that player's server account and cannot be undone without another reset.",
            "Confirm player password reset",MessageBoxButton.YesNo,
            MessageBoxImage.Warning)!=MessageBoxResult.Yes) return;
        try
        {
            var result=await _accounts.ResetPasswordAsync(PlayerUsername.Text,PlayerPassword.Password,
                SoapUsername.Text,SoapPassword.Password,AccountConnection(),CancellationToken.None);
            AccountsLog.Text=result;
            PlayerPassword.Clear();
        }
        catch(Exception ex) { Fail("Password reset refused",ex); }
    }

    private async void ListAccounts(object sender,RoutedEventArgs e)
    {
        try
        {
            AccountsLog.Text="Querying restricted owner SOAP account service…";
            var result=await _accounts.ListAsync(SoapUsername.Text,SoapPassword.Password,
                AccountConnection(),CancellationToken.None);
            AccountsLog.Text=result;
        }
        catch(Exception ex) { Fail("Account listing refused",ex); }
    }

    private void OpenRepository(object sender,RoutedEventArgs e) =>
        OpenUrl("https://github.com/WillDeVos/wow-retail-singleplayer");

    private void OpenBuildInstructions(object sender,RoutedEventArgs e) =>
        OpenUrl("https://github.com/WillDeVos/wow-retail-singleplayer/tree/main/native-launcher");
}
