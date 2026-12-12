using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

// Modal native picker handles its own controller input, just like the
// existing approval dialog. D-pad navigates, A selects, B cancels. No
// download begins merely by focusing a version.
internal sealed class HistoricalVersionPicker : Window
{
    private readonly ListBox versions;
    private readonly DispatcherTimer timer;
    private readonly LauncherPadPolicy pad=new();
    private uint? connected;
    public RetailVersionCatalog.Build? Chosen {get;private set;}
    public HistoricalVersionPicker(MainWindow owner,RetailVersionCatalog.Discovery discovery)
    {
        Owner=owner;Title="Choose exact Retail client version";WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Width=Math.Min(850,SystemParameters.WorkArea.Width-36);Height=Math.Min(660,SystemParameters.WorkArea.Height-36);
        MinWidth=340;MinHeight=300;ResizeMode=ResizeMode.CanResize;
        Background=new SolidColorBrush(Color.FromRgb(25,36,51));Foreground=Brushes.White;
        FontSize=18;
        var grid=new Grid{Margin=new Thickness(18)};
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        var heading=new TextBlock{Text="Select a specific client build",FontSize=23,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
        grid.Children.Add(heading);
        var status=new TextBlock{Text=discovery.Status+"\nD-pad: select version · A: review · B: cancel. Server compatibility is separate.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};
        Grid.SetRow(status,1);grid.Children.Add(status);
        versions=new ListBox{ItemsSource=discovery.Builds,DisplayMemberPath="Display",FontSize=17,
            Background=new SolidColorBrush(Color.FromRgb(38,56,79)),Foreground=Brushes.White};
        var style=new Style(typeof(ListBoxItem));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(10,9,10,9)));
        versions.ItemContainerStyle=style;
        ScrollViewer.SetHorizontalScrollBarVisibility(versions,ScrollBarVisibility.Disabled);
        Grid.SetRow(versions,2);grid.Children.Add(versions);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0)};
        var no=new Button{Content="Cancel",MinHeight=46,MinWidth=110,Margin=new Thickness(0,0,10,0),IsCancel=true};
        var yes=new Button{Content="Review selected version",MinHeight=46,MinWidth=210};
        no.Click+=(_,_)=>Close();yes.Click+=(_,_)=>SelectVersion();
        actions.Children.Add(no);actions.Children.Add(yes);Grid.SetRow(actions,3);grid.Children.Add(actions);
        Content=grid;
        versions.SelectedIndex=0;
        versions.MouseDoubleClick+=(_,_)=>SelectVersion();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){Close();e.Handled=true;}else if(e.Key==Key.Enter&&versions.IsKeyboardFocusWithin){SelectVersion();e.Handled=true;}};
        timer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher){Interval=TimeSpan.FromMilliseconds(70)};
        timer.Tick+=ReadPad;
        Loaded+=(_,_)=>{versions.Focus();pad.Reset();timer.Start();};
        Closed+=(_,_)=>timer.Stop();
    }
    private void SelectVersion()
    {
        if(versions.SelectedItem is RetailVersionCatalog.Build build){Chosen=build;DialogResult=true;}
    }
    private void ReadPad(object? sender,EventArgs e)
    {
        if(!IsActive){pad.Reset();connected=null;return;}
        try
        {
            if(!MainWindow.TryReadDialogPad(out var slot,out var buttons)){pad.Reset();connected=null;return;}
            if(connected!=slot){connected=slot;pad.Reset();}
            var action=pad.Sample(buttons,Environment.TickCount64);
            if(action==LauncherPadAction.Back){Close();return;}
            if(action==LauncherPadAction.Activate){SelectVersion();return;}
            int delta=action switch{LauncherPadAction.Up=>-1,LauncherPadAction.Down=>1,
                LauncherPadAction.Left=>-8,LauncherPadAction.Right=>8,_=>0};
            if(delta==0||versions.Items.Count==0)return;
            versions.SelectedIndex=Math.Clamp(versions.SelectedIndex+delta,0,versions.Items.Count-1);
            versions.ScrollIntoView(versions.SelectedItem);
        }
        catch(DllNotFoundException){timer.Stop();}
        catch(EntryPointNotFoundException){timer.Stop();}
        catch(BadImageFormatException){timer.Stop();}
    }
}
