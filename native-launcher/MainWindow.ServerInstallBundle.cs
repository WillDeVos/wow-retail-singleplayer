using System.IO;
using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private sealed record PreparedInstallContext(ServerInstallBundle.Result Bundle,ReleaseAsset Asset,
        string File,string Tag,long Epoch,string Folder);
    private PreparedInstallContext? _preparedInstall;
    private ProvisionedServiceBoundary _provisionedServiceBoundary=new();
    private sealed record StagedProvisioningContext(PreparedInstallContext Context,ServerInstallBundle.Transport Transport);
    private StagedProvisioningContext? _stagedProvisioning;
    private void ResetInstanceReadinessView()
    {
        if(InstanceReadinessPanel is null||ServerAdvancedExpander is null)return;
        InstanceReadinessPanel.Visibility=Visibility.Collapsed;
        ServerAdvancedExpander.Visibility=Visibility.Visible;
        if(WizardToolsReturnButton is not null)
            WizardToolsReturnButton.Content="Back to server preparation";
    }

    private void RefreshInstanceReadinessView()
    {
        if(InstanceReadinessPanel is null||InstanceReadinessButton is null
            ||InstanceReadinessReportText is null||InstanceReadinessCopyButton is null
            ||ServerAdvancedExpander is null||ServerHost is null||ServerUser is null
            ||ServerPort is null||ServerPlatform is null||ServerFingerprint is null
            ||ServerKeyPath is null)return;
        var verified=CurrentServerMatchesVerifiedSession();
        var snapshot=verified?_provisionedServiceBoundary.Inspect(
            ServerFingerprint.Text.Trim(),Platform(ServerPlatform)):default;
        var available=verified&&snapshot.Restricted;
        InstanceReadinessReportText.Text=snapshot.Report(verified);
        InstanceReadinessCopyButton.IsEnabled=available;
        if(!available)ResetInstanceReadinessView();
        InstanceReadinessButton.Visibility=available&&InstanceReadinessPanel.Visibility!=Visibility.Visible
            ?Visibility.Visible:Visibility.Collapsed;
    }

    private void OpenInstanceReadiness(object sender,RoutedEventArgs e)
    {
        RefreshInstanceReadinessView();
        if(!_advancedServerOpen||InstanceReadinessButton.Visibility!=Visibility.Visible)return;
        ServerAdvancedExpander.Visibility=Visibility.Collapsed;
        InstanceReadinessPanel.Visibility=Visibility.Visible;
        WizardToolsReturnButton.Content="Back to server tools";
        InstanceReadinessButton.Visibility=Visibility.Collapsed;
        WizardPanelViewport.ScrollToVerticalOffset(0);
        RefreshServerStepFocusCue();
        FocusAndReveal(InstanceReadinessRefreshButton);
    }

    private void CloseInstanceReadiness(object sender,RoutedEventArgs e)
    {
        ResetInstanceReadinessView();
        RefreshInstanceReadinessView();
        RefreshServerStepFocusCue();
        if(InstanceReadinessButton.IsVisible)FocusAndReveal(InstanceReadinessButton);
        else if(WizardToolsReturnButton.IsVisible)FocusAndReveal(WizardToolsReturnButton);
    }

    private void RecheckInstanceReadiness(object sender,RoutedEventArgs e)
    {
        RefreshServiceActionReadiness();
        WizardFeedback.Text="Local readiness reviewed. No server request sent.";
    }

    private void CopyInstanceReadiness(object sender,RoutedEventArgs e)
    {
        RefreshInstanceReadinessView();
        if(!InstanceReadinessCopyButton.IsEnabled)return;
        try
        {
            Clipboard.SetText(InstanceReadinessReportText.Text);
            WizardFeedback.Text="Local diagnostic summary copied.";
        }
        catch(System.Runtime.InteropServices.ExternalException)
        {
            WizardFeedback.Text="Clipboard unavailable. Review the summary on screen.";
        }
    }

    private bool HasStagedProvisioning()=>_stagedProvisioning is {} staged&&OwnsPreparedInstall(staged.Context);
    private bool CanRunProvisioning()=>HasStagedProvisioning()&&CanStagePreparedInstall();
    private bool OwnsPreparedInstall(PreparedInstallContext context) =>
        ReferenceEquals(context,_preparedInstall)&&ReferenceEquals(context.Asset,_stagedAsset)
        &&context.File==_stagedFile&&context.Tag==_stagedReleaseTag
        &&context.Epoch==_serverVerificationEpoch&&context.Folder==ServerStaging.Text.Trim()
        &&HasEligibleInstallBundle();
    private bool HasPreparedInstall() => _preparedInstall is {} context&&OwnsPreparedInstall(context);
    private bool CanStagePreparedInstall()=>HasPreparedInstall()&&CanPrepareInstallBundle();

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
        var folder=ServerStaging.Text.Trim();
        if(LauncherApprovalDialog.Ask(this,
            "Extract the verified Linux server archive into a new local private bundle? "+
            "Generate four fresh database names, SQL and configuration review files. "+
            "No SSH, database or service will be contacted or changed.",
            "Confirm local server bundle preparation")!=MessageBoxResult.Yes)return;
        if(!CanPrepareInstallBundle()||!ReferenceEquals(asset,_stagedAsset)||file!=_stagedFile
            ||tag!=_stagedReleaseTag||digest!=_stagedAsset?.Sha256||epoch!=_serverVerificationEpoch
            ||folder!=ServerStaging.Text.Trim())return;
        _preparedInstall=null;
        _stagedProvisioning=null;
        _stagePackageBusy=true;
        RefreshTransferControls();
        try
        {
            ServerLog.Text="Preparing verified package locally. No remote installation.";
            WizardFeedback.Text=ServerLog.Text;
            var result=await Task.Run(()=>ServerInstallBundle.Prepare(file,digest,
                Path.Combine(LocalSettings.Home,"prepared-server-bundles"),CancellationToken.None));
            if(ReferenceEquals(asset,_stagedAsset)&&file==_stagedFile&&tag==_stagedReleaseTag
                &&epoch==_serverVerificationEpoch&&folder==ServerStaging.Text.Trim()&&HasEligibleInstallBundle())
            {
                _preparedInstall=new(result,asset!,file,tag!,epoch,folder);
                ServerLog.Text="Local bundle prepared: "+result.DirectoryPath+
                    ". Stage the prepared bundle via pinned SSH when ready. No database or service installed.";
                WizardFeedback.Text="Local bundle prepared. Stage the prepared provisioning bundle next; no server changes.";
            }
            else
                ServerLog.Text="Local bundle retained. Server/package selection changed; prepare again for the current target.";
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException
            or ArgumentException or System.Security.Cryptography.CryptographicException)
        {
            if(epoch==_serverVerificationEpoch&&folder==ServerStaging.Text.Trim())
            {
                ServerLog.Text="Local bundle refused; no remote changes. Verify archive layout, checksum, disk and private folder.";
                WizardFeedback.Text=ServerLog.Text;
            }
        }
        finally
        {
            _stagePackageBusy=false;
            RefreshTransferControls();
        }
    }

    private async void StagePreparedInstallBundle(object sender,RoutedEventArgs e)
    {
        if(!CanStagePreparedInstall()||_preparedInstall is not {} context)return;
        if(LauncherApprovalDialog.Ask(this,
            "Upload the prepared provisioning bundle to the current verified SSH staging folder? "+
            "Only the extracted payload, manifest and guarded backend are transferred. "+
            "No database credentials, SQL execution or service activation.",
            "Confirm private provisioning bundle transfer")!=MessageBoxResult.Yes)return;
        if(!CanStagePreparedInstall()||!OwnsPreparedInstall(context))return;
        var profile=ReadRemoteProfile();
        _stagedProvisioning=null;
        _stagePackageBusy=true;
        RefreshTransferControls();
        ServerInstallBundle.Transport? transport=null;
        try
        {
            ServerLog.Text="Checking prepared payload and creating private transfer archive.";
            WizardFeedback.Text=ServerLog.Text;
            transport=await Task.Run(()=>ServerInstallBundle.CreateTransport(context.Bundle,CancellationToken.None));
            if(!OwnsPreparedInstall(context))
            {
                ServerLog.Text="Prepared transfer cancelled: server or package selection changed.";
                return;
            }
            ServerLog.Text="Transferring verified provisioning bundle. No installation.";
            WizardFeedback.Text=ServerLog.Text;
            var receipt=await _remote.StageVerifiedPackageAsync(profile,transport.FilePath,transport.Sha256,CancellationToken.None);
            if(OwnsPreparedInstall(context))
            {
                _stagedProvisioning=new(context,transport);
                ServerLog.Text="Provisioning bundle staged: "+receipt+
                    ". Run guarded provisioning only after preparing the pinned SQL assets and private MySQL admin option file.";
                WizardFeedback.Text="Bundle staged. Review SQL asset and private MySQL option-file prerequisites before provisioning.";
            }
        }
        catch(Exception ex)
        {
            if(OwnsPreparedInstall(context))
            {
                var failure=SshFailureSummary.Describe(ex);
                ServerLog.Text="Provisioning bundle transfer refused ("+failure.Code+"). No database or service action requested.";
                WizardFeedback.Text=ServerLog.Text;
            }
        }
        finally
        {
            // Generated archive is retained as local evidence. Never delete source payload.
            _stagePackageBusy=false;
            RefreshTransferControls();
        }
    }

    private async void RunGuardedProvisioning(object sender,RoutedEventArgs e)
    {
        if(!CanRunProvisioning()||_stagedProvisioning is not {} staged)return;
        if(LauncherApprovalDialog.Ask(this,
            "Provision a NEW private TrinityCore instance on the currently verified Linux SSH target? "+
            "This creates four new databases and a restricted database account, imports pinned official SQL, and writes private configuration. "+
            "Requires pre-existing ~/.wowrs/provisioning-assets and ~/.wowrs/mysql-provision.cnf. "+
            "No existing database or service will be selected; migrations and service activation remain disabled. "+
            "If interrupted, review the private attempt journal before retrying.",
            "Confirm guarded remote database provisioning")!=MessageBoxResult.Yes)return;
        if(!CanRunProvisioning()||!ReferenceEquals(staged,_stagedProvisioning)||!OwnsPreparedInstall(staged.Context))return;
        var profile=ReadRemoteProfile();
        _stagedProvisioning=null; // consume approval; never automatically retry.
        _stagePackageBusy=true;
        try
        {
            // Persist the local restriction BEFORE the existing remote action.
            // If the local record cannot be written, no remote request starts.
            try{_provisionedServiceBoundary.Begin(profile.HostKeySha256);}
            catch(InvalidOperationException)
            {
                ServerLog.Text="Local service ownership record could not be saved. No remote provisioning request started.";
                WizardFeedback.Text=ServerLog.Text;
                InvalidateServiceObservation();
                return;
            }
            InvalidateServiceObservation();
            RefreshTransferControls();
            ServerLog.Text="Guarded provisioning in progress. Do not retry if disconnected.";
            WizardFeedback.Text=ServerLog.Text;
            var receipt=await RemoteProvisioning.ExecuteAsync(profile,staged.Context.Bundle,staged.Transport,CancellationToken.None);
            _provisionedServiceBoundary.RecordReceipt(profile.HostKeySha256,receipt.Instance);
            if(OwnsPreparedInstall(staged.Context))
            {
                ServerLog.Text="New private instance "+receipt.Instance+" provisioned. "+
                    "Auth "+receipt.Auth+", characters "+receipt.Characters+", world "+receipt.World+
                    ", hotfixes "+receipt.Hotfixes+" tables. Migrations and service activation not performed.";
                WizardFeedback.Text="Database import receipt recorded. Review private instance readiness; migrations and services are not ready.";
            }
        }
        catch(Exception)
        {
            if(OwnsPreparedInstall(staged.Context))
            {
                ServerLog.Text="Provisioning did not return a verified receipt. Outcome may be uncertain. "+
                    "Review remote attempt and ownership journals before retrying. No service activation requested.";
                WizardFeedback.Text="Provisioning outcome needs review. Open private instance readiness; do not retry automatically.";
            }
        }
        finally
        {
            _stagePackageBusy=false;
            RefreshTransferControls();
        }
    }

    internal void SetSyntheticStagedProvisioningForQa()
    {
        if(_preparedInstall is not {} context||!OwnsPreparedInstall(context))return;
        _stagedProvisioning=new(context,new ServerInstallBundle.Transport(
            @"C:\synthetic\wowrs_0000000000000000-transport-000000000000.zip",new string('D',64)));
        RefreshStagePackageReadiness();
    }

    internal void SetSyntheticPreparedInstallForQa()
    {
        if(!HasEligibleInstallBundle()||_stagedAsset is not {} asset||_stagedFile is not {} file
            ||_stagedReleaseTag is not {} tag)return;
        var result=new ServerInstallBundle.Result(@"C:\synthetic\wowrs_0000000000000000",
            "wowrs_0000000000000000",new string('A',64),4,100,new string('B',64),new string('C',64));
        _preparedInstall=new(result,asset,file,tag,_serverVerificationEpoch,ServerStaging.Text.Trim());
        RefreshStagePackageReadiness();
    }
}
