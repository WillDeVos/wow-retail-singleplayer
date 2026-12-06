using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

public partial class MainWindow
{
    private bool _compactReady;
    private bool _stacked;
    private readonly Dictionary<TabItem,UIElement> _originalTabContent=new();
    private readonly Dictionary<TabItem,ScrollViewer> _compactViewers=new();
    private readonly Dictionary<Grid,PanelSnapshot> _originalPanels=new();
    private Grid? _overviewSplitGrid;
    private sealed record OriginalChild(UIElement Element,int Column,int Row);
    private sealed record PanelSnapshot(GridLength[] Columns,OriginalChild[] Children);

    private void InitializeCompactWorkspaces()
    {
        // Only capture original live XAML elements; no clones, view models,
        // new server operations, file IO, credentials or separate shell.
        foreach(var tab in MainTabs.Items.OfType<TabItem>())
            if(tab.Content is UIElement content)
                _originalTabContent.Add(tab,content);

        _overviewSplitGrid=OverviewWorkspace.Children.OfType<Grid>()
            .FirstOrDefault(g=>Grid.GetRow(g)==1 && g.ColumnDefinitions.Count==2);
        foreach(var panel in CompactTwoColumnPanels())
        {
            if(panel.ColumnDefinitions.Count!=2)continue;
            _originalPanels.Add(panel,new PanelSnapshot(
                panel.ColumnDefinitions.Cast<ColumnDefinition>()
                    .Select(col=>col.Width).ToArray(),
                panel.Children.Cast<UIElement>()
                    .Select(child=>new OriginalChild(child,
                        Grid.GetColumn(child),Grid.GetRow(child))).ToArray()));
        }
        _compactReady=true;
        ApplyCompactWorkspaces(ActualWidth>0?ActualWidth:Width);
    }

    private IEnumerable<Grid> CompactTwoColumnPanels()
    {
        yield return ClientWorkspace;
        yield return ReleasesWorkspace;
        yield return BackupsWorkspace;
        yield return PlayersWorkspace;
        yield return SettingsWorkspace;
        if(_overviewSplitGrid is not null)yield return _overviewSplitGrid;
    }

    private void WorkbenchSizeChanged(object sender,SizeChangedEventArgs e)
    {
        if(NavigationColumn is null)return;
        // Turn 1920x1080 physical streaming pixels into a genuinely readable handheld work area.
        var readable=UpdateRp6ReadabilityViewport(e.NewSize.Width,e.NewSize.Height);
        // Keep the saved-copy choices and recovery banner inside short effective viewports.
        if(SavedCopiesList is not null)
            SavedCopiesList.Height=readable.EffectiveHeightDip<800?56:82;
        var width=readable.EffectiveWidthDip;
        var layout=LauncherWorkspaceLayoutPolicy.ForWidth(Math.Max(1,width));
        NavigationColumn.Width=new GridLength(layout.SidebarDip,GridUnitType.Pixel);
        if(WizardPanelViewport is not null && e.NewSize.Height>0)
            WizardPanelViewport.MaxHeight=LauncherWizardViewportPolicy.MaximumContentHeightDip(
                width,readable.EffectiveHeightDip);
        if(_compactReady)
        {
            ApplyCompactWorkspaces(width);
            // Real WPF layout is asynchronous. Preserve only the selected
            // original control, never replay a click or resurrect an overlay.
            Dispatcher.BeginInvoke(new Action(RevealFocusedControlAfterResize),
                DispatcherPriority.Loaded);
        }
    }

    private void RevealFocusedControlAfterResize()
    {
        if(AllTasksOverlay.Visibility==Visibility.Visible
           || MainTabs.SelectedIndex<0)return;
        if(_controllerFocusedControl is not { } target
           || !IsWithin(target,MainTabs)
           || !IsUsableControllerControl(target))return;
        target.BringIntoView();
        RevealInCompactWorkspace(target);
    }

    internal void RevealFocusedControlAfterResizeForQa()=>
        RevealFocusedControlAfterResize();

    private void ApplyCompactWorkspaces(double availableWidth)
    {
        var mode=LauncherWorkspaceLayoutPolicy.ForWidth(Math.Max(1,availableWidth));
        NavigationColumn.Width=new GridLength(mode.SidebarDip,GridUnitType.Pixel);
        if(_stacked==mode.StackPanels)return;
        _stacked=mode.StackPanels;

        foreach(var entry in _originalPanels)
        {
            var grid=entry.Key;
            var saved=entry.Value;
            if(_stacked)
            {
                grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                grid.ColumnDefinitions[0].Width=new GridLength(1,GridUnitType.Star);
                grid.ColumnDefinitions[1].Width=new GridLength(0,GridUnitType.Pixel);
                foreach(var child in saved.Children)
                {
                    Grid.SetColumn(child.Element,0);
                    Grid.SetRow(child.Element,child.Column==1?1:0);
                }
            }
            else
            {
                foreach(var child in saved.Children)
                {
                    Grid.SetColumn(child.Element,child.Column);
                    Grid.SetRow(child.Element,child.Row);
                }
                grid.RowDefinitions.Clear();
                for(var col=0;col<saved.Columns.Length;col++)
                    grid.ColumnDefinitions[col].Width=saved.Columns[col];
            }
        }

        if(OverviewWorkspace.Children.OfType<UniformGrid>().FirstOrDefault() is { } cards)
            cards.Columns=mode.OverviewColumns;

        foreach(var tab in _originalTabContent.Keys)
        {
            var original=_originalTabContent[tab];
            if(_stacked)
            {
                // A vertical viewport makes every original page and wizard
                // reachable at 910×512 without painting visible scrollbars.
                // Controller BringIntoView, touch panning and wheel work.
                tab.Content=null;
                var viewer=new ScrollViewer
                {
                    Content=original,
                    Focusable=false,
                    CanContentScroll=false,
                    PanningMode=PanningMode.VerticalOnly,
                    VerticalScrollBarVisibility=ScrollBarVisibility.Hidden,
                    HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
                };
                _compactViewers[tab]=viewer;
                tab.Content=viewer;
            }
            else if(_compactViewers.Remove(tab,out var viewer))
            {
                tab.Content=null;
                viewer.Content=null;
                tab.Content=original;
            }
        }
        MainTabs.UpdateLayout();
    }

    internal void SetViewportWidthForQa(double width)=>ApplyCompactWorkspaces(width);
    internal bool IsWorkspaceStackedForQa=>_stacked;
    internal int WrappedWorkspacesForQa=>_compactViewers.Count;
    internal bool IsWorkspaceWrappedForQa(TabItem tab)=>
        _compactViewers.TryGetValue(tab,out var viewer)
        && ReferenceEquals(tab.Content,viewer)
        && ReferenceEquals(viewer.Content,_originalTabContent[tab]);
    internal bool IsOriginalWorkspaceRestoredForQa(TabItem tab)=>
        _originalTabContent.TryGetValue(tab,out var original)
        && ReferenceEquals(tab.Content,original);
    internal bool AreSplitPanelsStackedForQa()=>
        _originalPanels.Count==6 && _originalPanels.Keys.All(grid=>
            grid.RowDefinitions.Count==2 && grid.ColumnDefinitions[1].Width.Value==0
            && grid.Children.Cast<UIElement>().All(c=>Grid.GetColumn(c)==0));
    internal bool AreSplitPanelsOriginalForQa()=>
        _originalPanels.Count==6 && _originalPanels.All(entry=>
            entry.Key.RowDefinitions.Count==0 && entry.Value.Children.All(child=>
                Grid.GetColumn(child.Element)==child.Column
                && Grid.GetRow(child.Element)==child.Row));
}
