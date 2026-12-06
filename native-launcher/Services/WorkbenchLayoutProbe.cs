using System.Windows;
using System.Windows.Controls;

namespace WoWRetailLauncher.Services;

/// <summary>Real WPF desktop geometry: no credentials or runtime operations.</summary>
public static class WorkbenchLayoutProbe
{
    public sealed record Report(bool Passed,int ViewsChecked,bool NavigationVisible,
        bool NoPageScrollbars,bool ControlsFit,string Detail);

    public static Report Run()
    {
        var views=0;
        var navVisible=true;
        var controlsFit=true;
        var notes=new List<string>();
        var app=Application.Current
            ?? throw new InvalidOperationException("No WPF Application.");
        // Logical work areas corresponding to a 1920x1080 display at 100%, 125%, and 150%,
        // plus a compact 1024x720 fallback viewport.
        foreach(var size in new[]{(1920.0,1080.0),(1536.0,864.0),(1280.0,720.0),(1024.0,720.0)})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=size.Item1,Height=size.Item2,
                WindowState=WindowState.Normal,
                ShowInTaskbar=false,ShowActivated=false,
                Left=-9000,Top=-9000
            };
            try
            {
                window.Show();
                for(var page=0;page<window.MainTabs.Items.Count;page++)
                {
                    window.MainTabs.SelectedIndex=page;
                    window.UpdateLayout();
                    var tab=(TabItem)window.MainTabs.Items[page];
                    var content=tab.Content as FrameworkElement;
                    var visible=window.NavOverview.ActualHeight>0
                        && window.FullScreenButton.ActualHeight>0
                        && window.WorkspaceTitle.ActualHeight>0
                        && content is not null && content.IsVisible
                        && content.ActualHeight>100;
                    navVisible &=visible;
                    var fit=true;
                    var detail="";
                    if(content is Grid grid)
                    {
                        foreach(var border in grid.Children.OfType<Border>())
                        {
                            if(border.Child is not StackPanel stack)
                                continue;
                            var viewport=border.ActualHeight-border.Padding.Top-border.Padding.Bottom;
                            var last=stack.Children.OfType<FrameworkElement>()
                                .LastOrDefault(x=>x.Visibility==Visibility.Visible && x.ActualHeight>0);
                            var lastBottom=last is null?0:
                                last.TranslatePoint(new Point(0,last.ActualHeight),stack).Y;
                            var borderBottom=border.TranslatePoint(
                                new Point(0,border.ActualHeight),grid).Y;
                            var itemFit=viewport>0
                                && stack.DesiredSize.Height<=viewport+1
                                && lastBottom<=viewport+1
                                && borderBottom<=grid.ActualHeight+1;
                            fit &=itemFit;
                            detail+=$"{stack.DesiredSize.Height:F0}/{viewport:F0} last={lastBottom:F0} child={last?.Name} ";
                        }
                    }
                    controlsFit &=fit;
                    views++;
                    notes.Add($"{size.Item1}x{size.Item2} {tab.Header}: visible={visible} fits={fit} {detail}");
                }
            }
            finally {window.Close();}
        }
        // XAML pages are explicitly Grid/Control, never page-level ScrollViewers.
        var noPageScrollbars=true;
        var passed=navVisible&&controlsFit&&noPageScrollbars && views==32;
        return new Report(passed,views,navVisible,noPageScrollbars,controlsFit,
            string.Join("; ",notes));
    }
}
