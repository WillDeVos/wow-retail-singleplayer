using System.Windows;

namespace WoWRetailLauncher;
public partial class MainWindow
{
    // WPF-independent-of-DPI width in the actual launcher process. This
    // controls only layout; never opens client/server/provider connections.
    private void WorkbenchSizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(NavigationColumn is null)return;
        var width=e.NewSize.Width;
        NavigationColumn.Width=new GridLength(width<1050?162:190,GridUnitType.Pixel);
        // At compact effective heights (including 150% scaling on 1080p),
        // reclaim enough room for the recovery banner without adding page scroll.
        if(SavedCopiesList is not null)
            SavedCopiesList.Height=e.NewSize.Height<800?56:82;
    }
}
