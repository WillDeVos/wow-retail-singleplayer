using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using WoWRetailLauncher.Services;

namespace WoWRetailLauncher;

/// <summary>First-party read-only information, dismissible by A, B, Esc or touch.</summary>
public partial class LauncherNoticeDialog : Window
{
    private readonly LauncherPadPolicy _pad=new();
    private DispatcherTimer? _timer;
    private uint? _connected;
    private bool _dismissed;
    public bool Dismissed=>_dismissed;

    internal LauncherNoticeDialog(string message,string heading,bool syntheticOnly=false)
    {
        InitializeComponent();
        Title=heading;
        NoticeHeading.Text=heading;
        NoticeBody.Text=message;
        if(!syntheticOnly)
        {
            _timer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher)
                {Interval=TimeSpan.FromMilliseconds(70)};
            _timer.Tick+=ReadController;
        }
    }

    public static MessageBoxResult Show(MainWindow owner,string message,string heading)
    {
        var dialog=new LauncherNoticeDialog(message,heading){Owner=owner};
        dialog.ShowDialog();
        return MessageBoxResult.OK;
    }

    private void NoticeLoaded(object sender,RoutedEventArgs e)
    {
        NoticeDismissButton.Focus();
        Keyboard.Focus(NoticeDismissButton);
        _pad.Reset();
        _timer?.Start();
    }
    private void NoticeClosed(object? sender,EventArgs e)=>_timer?.Stop();
    private void ReadController(object? sender,EventArgs e)
    {
        if(!IsActive){_pad.Reset();_connected=null;return;}
        try
        {
            if(!MainWindow.TryReadDialogPad(out var slot,out var buttons))
            { _pad.Reset();_connected=null;return; }
            if(slot!=_connected){_connected=slot;_pad.Reset();}
            var action=_pad.Sample(buttons,Environment.TickCount64);
            ApplyAction(action);
        }
        catch(DllNotFoundException){_timer?.Stop();}
        catch(EntryPointNotFoundException){_timer?.Stop();}
        catch(BadImageFormatException){_timer?.Stop();}
    }
    private void ApplyAction(LauncherPadAction action)
    {
        if(action is LauncherPadAction.Back or LauncherPadAction.Activate)
            Dismiss();
    }
    private void NoticeKeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape){Dismiss();e.Handled=true;}
    }
    private void DismissNotice(object sender,RoutedEventArgs e)=>Dismiss();
    private void Dismiss()
    {
        if(_dismissed)return;
        _dismissed=true;
        Close();
    }
    internal void ControllerActionForQa(LauncherPadAction action)=>ApplyAction(action);
}
