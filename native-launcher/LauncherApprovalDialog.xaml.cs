using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using WoWRetailLauncher.Services;
namespace WoWRetailLauncher;
// Modal WPF approval owns controller input while inactive MainWindow cannot act.
public partial class LauncherApprovalDialog : Window
{
    private readonly LauncherPadPolicy _pad=new();
    private DispatcherTimer? _timer;
    private uint? _connected;
    private bool _modal, _completed, _yesSelected;
    public bool Approved {get;private set;}
    internal LauncherApprovalDialog(string question,string heading,bool syntheticOnly=false)
    {
        InitializeComponent();
        Title=heading;
        ApprovalHeading.Text=heading;
        ApprovalDescription.Text=question;
        RejectApprovalButton.GotKeyboardFocus+=(_,_)=>_yesSelected=false;
        AcceptApprovalButton.GotKeyboardFocus+=(_,_)=>_yesSelected=true;
        if(!syntheticOnly)
        {
            _timer=new DispatcherTimer(DispatcherPriority.Background,Dispatcher)
                {Interval=TimeSpan.FromMilliseconds(70)};
            _timer.Tick+=ReadController;
        }
    }
    public static MessageBoxResult Ask(MainWindow owner,string question,string heading)
    {
        var dialog=new LauncherApprovalDialog(question,heading){Owner=owner,_modal=true};
        dialog.ShowDialog();
        return dialog.Approved?MessageBoxResult.Yes:MessageBoxResult.No;
    }
    private void ApprovalLoaded(object sender,RoutedEventArgs e)
    {
        _yesSelected=false;
        RejectApprovalButton.Focus();
        Keyboard.Focus(RejectApprovalButton);
        _pad.Reset();
        _timer?.Start();
    }
    private void ApprovalClosed(object? sender,EventArgs e)=>_timer?.Stop();
    private void ReadController(object? sender,EventArgs e)
    {
        if(!IsActive){_pad.Reset();_connected=null;return;}
        try
        {
            if(!MainWindow.TryReadDialogPad(out var slot,out var buttons))
            { _pad.Reset();_connected=null;return; }
            if(_connected!=slot){_connected=slot;_pad.Reset();}
            var action=_pad.Sample(buttons,Environment.TickCount64);
            if(action!=LauncherPadAction.None) ApplyAction(action);
        }
        catch(DllNotFoundException){_timer?.Stop();}
        catch(EntryPointNotFoundException){_timer?.Stop();}
        catch(BadImageFormatException){_timer?.Stop();}
    }
    private void ApplyAction(LauncherPadAction action)
    {
        if(_completed)return;
        var step=LauncherApprovalPolicy.Apply(_yesSelected,action);
        if(step.Outcome==LauncherApprovalOutcome.Refuse){Complete(false);return;}
        if(step.Outcome==LauncherApprovalOutcome.Approve){Complete(true);return;}
        if(action is LauncherPadAction.Left or LauncherPadAction.Right
            or LauncherPadAction.Up or LauncherPadAction.Down)
        {
            _yesSelected=step.YesSelected;
            var target=step.YesSelected?AcceptApprovalButton:RejectApprovalButton;
            target.Focus();Keyboard.Focus(target);
        }
    }
    private void ApprovalKeyDown(object sender,KeyEventArgs e)
    {
        if(e.Key==Key.Escape){Complete(false);e.Handled=true;}
    }
    private void RejectClick(object sender,RoutedEventArgs e)=>Complete(false);
    private void AcceptClick(object sender,RoutedEventArgs e)=>Complete(true);
    private void Complete(bool approve)
    {
        if(_completed)return;
        _completed=true;Approved=approve;
        if(_modal)DialogResult=approve;
        else Close(); // synthetic WPF layout tests use Show(), no real modal
    }
    internal void ControllerActionForQa(LauncherPadAction action)=>ApplyAction(action);
    internal void FocusYesForQa(){_yesSelected=true;AcceptApprovalButton.Focus();Keyboard.Focus(AcceptApprovalButton);}
}
