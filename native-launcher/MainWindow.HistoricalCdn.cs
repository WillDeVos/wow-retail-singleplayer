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
        ClientStatus.Text="Caching exact 12.1.5.70961 metadata from Blizzard CDN. No game installation or login.";
        try
        {
            // Snapshot protected paths on the UI thread, not during worker execution.
            var protectedRoots=new[]{OriginalPath.Text,_settings.SelectedClientCopy};
            var progress=new Progress<HistoricalCdnCache.Progress>(p=>
            {
                double portion=p.Total>0?Math.Clamp((double)p.Received/p.Total,0,1):0;
                CopyProgressBar.Value=Math.Min(100,(p.Complete+portion)*100/p.Count);
                CopyProgressLabel.Text=$"{p.Complete}/{p.Count} objects · {p.Name} · "
                    +$"{GiB(p.Received)} / {GiB(p.Total)}"+(p.Reused?" · cache hit":"");
            });
            var result=await Task.Run(()=>new HistoricalCdnCache(selected,protectedRoots)
                .PreparePinnedMetadataAsync(progress,cancel.Token));
            CopyProgressBar.Value=100;
            CopyProgressLabel.Text=$"{result.Objects} verified metadata objects · {result.Reused} reused · {GiB(result.EncodedBytes)}";
            ClientStatus.Text="Historical metadata cached. Full game assembly, archive indexes and playable client verification are not implemented.";
            Status("Pinned CDN metadata verified; existing client files unchanged.");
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
            _copyCancellation=null;_historicalMetadataBusy=false;
            PauseCopyButton.Content=oldPause;
            PauseCopyButton.IsEnabled=false;
            PauseCopyButton.Visibility=Visibility.Collapsed;
            ResumeCopyButton.IsEnabled=true;
            CheckSpaceInternal();
        }
    }
}
