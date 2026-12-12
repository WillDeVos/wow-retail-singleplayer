using System.IO;
using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _historicalMetadataBusy;
    private async void DownloadSpecificVersion(object sender,RoutedEventArgs e)
    {
        if(_launcherUpdateBusy||ComponentTransferBusy||_copyCancellation!=null||_requiredBuildSearchBusy)return;
        if(string.IsNullOrWhiteSpace(_settings.CacheDirectory))
        {
            ClientStatus.Text="Choose and apply a shared cache folder before downloading a client version.";
            CacheFolder.Focus();return;
        }
        string selected=_settings.CacheDirectory;
        string?[] protectedRoots={OriginalPath.Text,_settings.SelectedClientCopy,_settings.CopiesDirectory,
            _settings.BackupDirectory,_settings.LocalServerDirectory,LocalSettings.Home};
        _historicalMetadataBusy=true;
        using var cancel=new CancellationTokenSource();
        _copyCancellation=cancel;
        var oldPause=PauseCopyButton.Content;
        PauseCopyButton.Content="Pause CDN download";
        PauseCopyButton.Visibility=Visibility.Visible;PauseCopyButton.IsEnabled=true;
        CreateCopyButton.IsEnabled=false;ResumeCopyButton.IsEnabled=false;
        CopyProgressBar.IsIndeterminate=true;
        try
        {
            RefreshTransferControls();
            ClientStatus.Text="Loading exact Retail build profiles. No game download yet.";
            ClientCachePolicy.Inspect(selected,0,protectedRoots);
            var discovery=await RetailVersionCatalog.DiscoverAsync(cancel.Token);
            cancel.Token.ThrowIfCancellationRequested();
            var dialog=new HistoricalVersionPicker(this,discovery);
            if(dialog.ShowDialog()!=true||dialog.Chosen is not { } build)
            {ClientStatus.Text="Version selection cancelled.";return;}
            var progress=new Progress<string>(message=>CopyProgressLabel.Text=message);
            ClientStatus.Text="Checking "+build.Version+" from pinned CDN metadata.";
            if(!build.ValidatedPipeline)
            {
                var probe=await Task.Run(()=>RetailVersionCatalog.ProbeAsync(build,selected,protectedRoots,progress,cancel.Token));
                CopyProgressBar.IsIndeterminate=false;CopyProgressBar.Value=100;
                ClientStatus.Text=build.Version+": "+probe.Manifests+" manifests verified ("+GiB(probe.Bytes)+
                    "). Full installation for this build is not validated; no fallback to another build.";
                return;
            }
            var installer=new HistoricalInstallation(selected,protectedRoots);
            var prepared=await Task.Run(async()=>
            {
                var planner=new HistoricalClientPlanner(selected,protectedRoots);
                var inputs=await planner.ReadBulkInputsAsync(cancel.Token);
                var bulk=new HistoricalBulkAcquisition(selected,protectedRoots);
                var catalog=await bulk.ResolveAllAsync(inputs.Inventory,inputs.Config,progress,cancel.Token);
                return await installer.PrepareAsync(catalog,inputs.Config,progress,cancel.Token);
            },cancel.Token);
            var review=ClientCachePolicy.Inspect(selected,0,protectedRoots);
            string details="Selected "+build.Version+" (server-required build).\n"+
                "Verified catalog objects: "+prepared.AllSources.Count.ToString("N0")+"\n"+
                "Candidate installation: "+GiB(prepared.ExactCandidateBytes)+"\n"+
                "Uncached payload: "+GiB(prepared.MissingCacheBytes)+"\n"+
                "Conservative additional space including cache and reserve: "+GiB(prepared.MinimumAdditionalBytes)+"\n"+
                "Currently free: "+GiB(review.AvailableBytes)+"\n"+
                "This experimental candidate is not launch-enabled. Existing clients remain unchanged.";
            ClientStatus.Text=details;
            cancel.Token.ThrowIfCancellationRequested();
            bool full=false;
            if(review.AvailableBytes>=prepared.MinimumAdditionalBytes)
                full=LauncherApprovalDialog.Ask(this,details+"\n\nDownload and assemble the FULL selected version now?","Confirm full historical download")==MessageBoxResult.Yes;
            if(!full)
            {
                if(LauncherApprovalDialog.Ask(this,"Download and verify the smaller installation test for "+build.Version+
                    " (loose files and required metadata, not the whole game)?\nExisting verified objects are reused. No game launch.",
                    "Test specific version download")!=MessageBoxResult.Yes)
                {ClientStatus.Text=details+"\nNo game payload transfer approved.";return;}
            }
            cancel.Token.ThrowIfCancellationRequested();
            var result=await Task.Run(()=>installer.StageAsync(prepared,full,true,progress,cancel.Token),cancel.Token);
            CopyProgressBar.IsIndeterminate=false;CopyProgressBar.Value=100;
            ClientStatus.Text=(full?"Complete catalog payload staged":"Supplementary download test passed")+" for "+build.Version+
                ". Not launch-enabled. Candidate: "+result.Receipt.OutputDirectory;
            Status("Selected historical version staged; existing clients unchanged.");
        }
        catch(OperationCanceledException){ClientStatus.Text="Download paused. Choose the exact same version again to reuse verified cached objects.";}
        catch(Exception ex){ClientStatus.Text="Selected version download not completed: "+ex.Message;}
        finally
        {
            CopyProgressBar.IsIndeterminate=false;
            _copyCancellation=null;_historicalMetadataBusy=false;
            PauseCopyButton.Content=oldPause;PauseCopyButton.IsEnabled=false;
            PauseCopyButton.Visibility=Visibility.Collapsed;
            ResumeCopyButton.IsEnabled=true;CheckSpaceInternal();RefreshTransferControls();
        }
    }

    private async void PrepareHistoricalCdnMetadata(object sender,RoutedEventArgs e)
    {
        if(_launcherUpdateBusy||ComponentTransferBusy||_copyCancellation!=null||_requiredBuildSearchBusy)return;
        if(string.IsNullOrWhiteSpace(_settings.CacheDirectory))
        {
            ClientStatus.Text="Choose and apply a shared cache folder before downloading historical metadata.";
            CacheFolder.Focus();
            return;
        }
        var selected=_settings.CacheDirectory;
        _historicalMetadataBusy=true;
        using var cancel=new CancellationTokenSource();
        _copyCancellation=cancel;
        var oldPause=PauseCopyButton.Content;
        PauseCopyButton.Content="Pause CDN download";
        PauseCopyButton.Visibility=Visibility.Visible;
        PauseCopyButton.IsEnabled=true;
        CreateCopyButton.IsEnabled=false;
        ResumeCopyButton.IsEnabled=false;
        CopyProgressBar.Value=0;
        ClientStatus.Text="Resolving exact 12.1.5.70961 metadata and executable. No game installation or login.";
        try
        {
            RefreshTransferControls();
            // Snapshot protected paths on the UI thread, not during worker execution.
            var protectedRoots=new[]{OriginalPath.Text,_settings.SelectedClientCopy};
            CopyProgressBar.IsIndeterminate=true;
            var progress=new Progress<string>(message=>CopyProgressLabel.Text=message);
            var result=await Task.Run(()=>new HistoricalClientPlanner(selected,protectedRoots)
                .PrepareAsync(progress,cancel.Token));
            CopyProgressBar.IsIndeterminate=false;
            CopyProgressBar.Value=100;
            CopyProgressLabel.Text="Exact executable verified · "+result.Budget.UniqueObjects.ToString("N0")
                +" unique objects · "+GiB(result.Budget.MissingEncodedBytes)+" uncached payload";
            ClientStatus.Text="Historical Wow.exe verified. Exact unique encoded candidate: "+GiB(result.Budget.UniqueEncodedBytes)
                +"; verified cached: "+GiB(result.Budget.VerifiedCachedBytes)+". Full CASC assembly and gameplay are not ready.";
            Status("Exact historical executable verified; existing client files unchanged.");
        }
        catch(OperationCanceledException)
        {
            ClientStatus.Text="CDN download paused. Select Prepare historical CDN metadata again to resume verified-size partials.";
        }
        catch(Exception ex)
        {
            ClientStatus.Text="Historical metadata not complete: "+ex.Message;
        }
        finally
        {
            CopyProgressBar.IsIndeterminate=false;
            _copyCancellation=null;_historicalMetadataBusy=false;
            PauseCopyButton.Content=oldPause;
            PauseCopyButton.IsEnabled=false;
            PauseCopyButton.Visibility=Visibility.Collapsed;
            ResumeCopyButton.IsEnabled=true;
            CheckSpaceInternal();
            RefreshTransferControls();
        }
    }
}
