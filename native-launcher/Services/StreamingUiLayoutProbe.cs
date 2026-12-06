using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WoWRetailLauncher.Services;

/// <summary>
/// Real off-screen original Windows WPF UI test with synthetic button inputs.
/// Saves an actual native UI screenshot of the Settings streaming panel.
/// No XInput device required; no UAC, network, streaming hosts or files touched
/// other than the disposable test screenshot/report.
/// </summary>
public static class StreamingUiLayoutProbe
{
    public sealed record Scenario(int ScalePercent,bool HostPickerWorks,
        bool TouchTargetLargeEnough,bool BackClosesHub,bool NoPageScrollbars,
        bool PanelFits);
    public sealed record Report(bool Passed,bool SyntheticOnly,
        int ViewportsChecked,string ScreenshotName,IReadOnlyList<Scenario> Scenarios);

    public static Report Run(string reportPath)
    {
        var cases=new List<Scenario>();
        var shot=Path.ChangeExtension(reportPath,".png");
        foreach(var scale in new[] {100,125,150})
        {
            var window=new MainWindow(skipStartup:true)
            {
                Width=1920.0*100/scale,Height=1080.0*100/scale,
                WindowState=WindowState.Normal,ShowInTaskbar=false,
                ShowActivated=false,Left=-10000,Top=-10000
            };
            try
            {
                window.Show();
                window.MainTabs.SelectedItem=window.SettingsTab;
                window.StreamingSelectSunshine.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                window.UpdateLayout();
                var sunshine=window.StreamingEntryStatus.Text.Contains(
                    "Sunshine",StringComparison.Ordinal)
                    && window.StreamingManageButton.IsEnabled;
                window.StreamingSelectApollo.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                window.UpdateLayout();
                var apollo=window.StreamingEntryStatus.Text.Contains(
                    "Apollo",StringComparison.Ordinal)
                    && window.StreamingManageButton.IsEnabled;
                window.StreamingSelectSunshine.RaiseEvent(new RoutedEventArgs(
                    System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
                window.UpdateLayout();
                var touch=window.StreamingManageButton.MinHeight>=44
                    && window.StreamingSelectSunshine.MinHeight>=44
                    && window.StreamingSelectApollo.MinHeight>=44;
                var panel=window.SettingsWorkspace;
                var columns=panel.Children.OfType<Border>().ToArray();
                var fit=columns.Length==2 && columns.All(border=>
                {
                    if(border.Child is not StackPanel stack)return false;
                    var usable=border.ActualHeight-border.Padding.Top-border.Padding.Bottom;
                    return usable>0 && stack.DesiredSize.Height<=usable+1;
                });

                if(scale==100)
                {
                    // Render genuine native WPF visual tree, not an illustration.
                    var size=new Size(window.ActualWidth,window.ActualHeight);
                    window.Measure(size);
                    window.Arrange(new Rect(size));
                    var image=new RenderTargetBitmap(
                        (int)Math.Ceiling(size.Width),(int)Math.Ceiling(size.Height),
                        96,96,PixelFormats.Pbgra32);
                    image.Render(window);
                    var png=new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(image));
                    using var output=new FileStream(shot,FileMode.CreateNew);
                    png.Save(output);
                }

                // B returns from the actual in-window task hub.
                window.AllTasksOverlay.Visibility=Visibility.Visible;
                window.SimulateGamepadForQa(0);
                window.SimulateGamepadForQa(ControllerNavigationPolicy.B);
                var back=window.AllTasksOverlay.Visibility==Visibility.Collapsed;
                var noScroll=!panel.Children.OfType<ScrollViewer>().Any();
                cases.Add(new(scale,sunshine&&apollo,touch,back,noScroll,fit));
            }
            finally {window.Close();}
        }
        return new Report(cases.Count==3 && cases.All(x=>
            x.HostPickerWorks&&x.TouchTargetLargeEnough&&x.BackClosesHub
            &&x.NoPageScrollbars&&x.PanelFits),
            true,cases.Count,Path.GetFileName(shot),cases);
    }
}
