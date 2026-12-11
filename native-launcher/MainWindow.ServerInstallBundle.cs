using System.IO;
using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool HasEligibleInstallBundle() =>
        CurrentStageDecision().CanStage&&_stagedAsset is {Component:"Server",Platform:"Linux"}
        &&ServerInstallBundle.Supported(_stagedFile);

    private bool CanPrepareInstallBundle() =>
        !ComponentTransferBusy&&!_launcherUpdateBusy&&!StreamingMutationBusy&&!ManagementActionBusy
        &&HasEligibleInstallBundle();

    private async void PrepareInstallBundle(object sender,RoutedEventArgs e)
    {
        if(!CanPrepareInstallBundle()||_stagedFile is not {} file||_stagedAsset?.Sha256 is not {} digest)return;
        var asset=_stagedAsset;
        var tag=_stagedReleaseTag;
        var epoch=_serverVerificationEpoch;
        if(LauncherApprovalDialog.Ask(this,
            "Extract the verified Linux server archive into a new local private bundle? "+
            "Generate four fresh database names, SQL and configuration review files. "+
            "No SSH, database or service will be contacted or changed.",
            "Confirm local server bundle preparation")!=MessageBoxResult.Yes)return;
        if(!CanPrepareInstallBundle()||!ReferenceEquals(asset,_stagedAsset)||file!=_stagedFile
            ||tag!=_stagedReleaseTag||digest!=_stagedAsset?.Sha256||epoch!=_serverVerificationEpoch)return;
        _stagePackageBusy=true;
        RefreshTransferControls();
        try
        {
            ServerLog.Text="Preparing verified package locally. No remote installation.";
            var result=await Task.Run(()=>ServerInstallBundle.Prepare(file,digest,
                Path.Combine(LocalSettings.Home,"prepared-server-bundles"),CancellationToken.None));
            ServerLog.Text="Local bundle prepared: "+result.DirectoryPath+
                ". Review configuration, SQL, payload manifest and guarded provisioner. No database or service installed.";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException
            or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            ServerLog.Text="Local bundle refused; no remote changes. Verify archive layout, checksum, disk and private folder.";
        }
        finally
        {
            _stagePackageBusy=false;
            RefreshTransferControls();
        }
    }
}
