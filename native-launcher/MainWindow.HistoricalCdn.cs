using System.IO;
using System.Windows;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _historicalMetadataBusy;
    private async void PrepareHistoricalCdnMetadata(object sender,RoutedEventArgs e)
    {
        if(_historicalMetadataBusy || _copyCancellation!=null || _requiredBuildSearchBusy)return;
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
        }
    }
}
